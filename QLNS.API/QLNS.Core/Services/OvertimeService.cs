using Microsoft.EntityFrameworkCore;
using QLNS.Core.Common;
using QLNS.Core.Dto;
using QLNS.Core.Interfaces;
using QLNS.Core.Interfaces.IService;
using QLNSCore.Entities;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace QLNS.Core.Services
{
    public class OvertimeService : IOvertimeService
    {
        private readonly IUnitOfWork _uow;
        private readonly ICompanySettingService _settingService;

        public OvertimeService(IUnitOfWork uow, ICompanySettingService settingService)
        {
            _uow = uow;
            _settingService = settingService;
        }

        private static decimal ResolveMultiplier(OvertimeType otType) => otType switch
        {
            OvertimeType.Weekend => 1.50m,
            OvertimeType.Holiday => 2.00m,
            _ => 1.00m
        };

        private static OvertimeType ResolveOtTypeFromMultiplier(decimal multiplier)
        {
            if (Math.Abs(multiplier - 1.00m) < 0.005m) return OvertimeType.Weekday;
            if (Math.Abs(multiplier - 1.50m) < 0.005m) return OvertimeType.Weekend;
            if (Math.Abs(multiplier - 2.00m) < 0.005m) return OvertimeType.Holiday;
            return OvertimeType.Custom;
        }

        private static OvertimeType ResolveDefaultOtType(DateOnly date) =>
            date.DayOfWeek == DayOfWeek.Sunday ? OvertimeType.Weekend : OvertimeType.Weekday;

        private static (OvertimeType OtType, decimal Multiplier) ResolveOtRate(
            OvertimeType? requestedType,
            decimal? requestedMultiplier,
            DateOnly date)
        {
            if (requestedMultiplier.HasValue)
            {
                var mult = Math.Round(requestedMultiplier.Value, 2);
                if (mult < 0.50m || mult > 5.00m)
                    throw new InvalidOperationException("Mức lương OT phải nằm trong khoảng từ 50% (0.5x) đến 500% (5.0x).");
                return (ResolveOtTypeFromMultiplier(mult), mult);
            }

            var otType = requestedType ?? ResolveDefaultOtType(date);
            return otType == OvertimeType.Custom ? (OvertimeType.Weekday, 1.00m) : (otType, ResolveMultiplier(otType));
        }

        private static OvertimeRequestDto MapToDto(OvertimeRequest entity, Attendance? att = null)
        {
            var otType = entity.OtType != 0 ? entity.OtType : ResolveDefaultOtType(entity.Date);
            var multiplier = entity.Multiplier > 0 ? entity.Multiplier : ResolveMultiplier(otType);
            return new OvertimeRequestDto
            {
                Id = entity.Id,
                EmployeeId = entity.EmployeeId,
                EmployeeCode = entity.Employee?.Code ?? string.Empty,
                EmployeeName = entity.EmployeeName,
                DepartmentName = entity.Employee?.DepartmentName ?? string.Empty,
                Date = entity.Date,
                StartTime = entity.StartTime,
                EndTime = entity.EndTime,
                RegisteredHours = entity.RegisteredHours,
                OtType = otType,
                Multiplier = multiplier,
                CompensationType = entity.CompensationType != 0 ? entity.CompensationType : OvertimeCompensationType.CompensatoryLeave,
                Reason = entity.Reason,
                Status = entity.Status,
                ApprovedBy = entity.ApprovedBy,
                ApproverNote = entity.ApproverNote,
                CreatedDate = entity.CreatedDate,
                ActualCheckIn = att?.CheckIn,
                ActualCheckOut = att?.CheckOut,
                ActualHoursWorked = att?.HoursWorked
            };
        }

        private async Task<List<OvertimeRequestDto>> MapListWithAttendanceAsync(List<OvertimeRequest> items)
        {
            if (items.Count == 0) return new List<OvertimeRequestDto>();

            var empIds = items.Select(x => x.EmployeeId).Distinct().ToList();
            var minDate = items.Min(x => x.Date);
            var maxDate = items.Max(x => x.Date);

            var attendances = await _uow.AttendanceRepository
                .Query()
                .Where(a => empIds.Contains(a.EmployeeId) && a.Date >= minDate && a.Date <= maxDate)
                .ToListAsync();

            var attLookup = attendances
                .GroupBy(a => (a.EmployeeId, a.Date))
                .ToDictionary(g => g.Key, g => g.First());

            return items.Select(item =>
            {
                attLookup.TryGetValue((item.EmployeeId, item.Date), out var att);
                return MapToDto(item, att);
            }).ToList();
        }

        private async Task SyncAttendanceOvertimeAsync(Guid employeeId, DateOnly date)
        {
            var attendance = await _uow.AttendanceRepository
                .Query()
                .FirstOrDefaultAsync(a => a.EmployeeId == employeeId && a.Date == date);

            if (attendance == null) return;

            var approvedOtHours = await _uow.OvertimeRequestRepository
                .Query()
                .Where(o => o.EmployeeId == employeeId && o.Date == date && o.Status == OvertimeStatus.Approved)
                .SumAsync(o => (decimal?)o.RegisteredHours) ?? 0m;

            var (regHours, otHours, totalHours) = PayrollCalculator.CalculateDailyWorkingHours(
                attendance.CheckIn, attendance.CheckOut, approvedOtHours);

            attendance.RegularHours = regHours;
            attendance.OvertimeHours = otHours;
            attendance.HoursWorked = totalHours;
            await _uow.AttendanceRepository.UpdateAsync(attendance.Id, attendance);
        }

        private async Task CreditCompensatoryLeaveAsync(Employee employee, int year, decimal hoursDiff)
        {
            if (Math.Abs(hoursDiff) < 0.01m) return;

            var setting = await _settingService.GetRawSettingsAsync();
            var hoursPerDay = setting.HoursPerCompDay > 0 ? setting.HoursPerCompDay : 8.0m;
            var defaultAnnualDays = Math.Round(setting.MonthlyPaidLeaveDays * 12m, 2);
            var daysDelta = Math.Round(hoursDiff / hoursPerDay, 2);
            var balance = await _uow.LeaveBalanceRepository
                .Query()
                .FirstOrDefaultAsync(b => b.EmployeeId == employee.Id && b.Year == year);

            if (balance == null)
            {
                if (daysDelta <= 0) return;
                await _uow.LeaveBalanceRepository.AddAsync(new LeaveBalance
                {
                    Id = Guid.NewGuid(),
                    EmployeeId = employee.Id,
                    EmployeeName = employee.FullName,
                    Year = year,
                    TotalLeaveDays = Math.Round(defaultAnnualDays + daysDelta, 2),
                    UsedLeaveDays = 0m,
                    RemainingLeaveDays = Math.Round(defaultAnnualDays + daysDelta, 2)
                });
            }
            else
            {
                balance.TotalLeaveDays = Math.Max(0m, Math.Round(balance.TotalLeaveDays + daysDelta, 2));
                balance.RemainingLeaveDays = Math.Max(0m, Math.Round(balance.TotalLeaveDays - balance.UsedLeaveDays, 2));
                await _uow.LeaveBalanceRepository.UpdateAsync(balance.Id, balance);
            }
        }

        public async Task<IEnumerable<OvertimeRequestDto>> GetMyRequestsAsync(string userIdentifier)
        {
            var employee = await _uow.EmployeeRepository.GetByIdentifierAsync(userIdentifier);
            if (employee == null) return Enumerable.Empty<OvertimeRequestDto>();

            var items = await _uow.OvertimeRequestRepository
                .Query().Include(o => o.Employee)
                .Where(o => o.EmployeeId == employee.Id)
                .OrderByDescending(o => o.Date).ThenByDescending(o => o.CreatedDate)
                .ToListAsync();

            return await MapListWithAttendanceAsync(items);
        }

        public async Task<IEnumerable<OvertimeRequestDto>> GetAllRequestsAsync()
        {
            var items = await _uow.OvertimeRequestRepository
                .Query().Include(o => o.Employee)
                .OrderByDescending(o => o.Date).ThenByDescending(o => o.CreatedDate)
                .ToListAsync();

            return await MapListWithAttendanceAsync(items);
        }

        public async Task<IEnumerable<OvertimeRequestDto>> GetPendingApprovalsAsync()
        {
            var items = await _uow.OvertimeRequestRepository
                .Query().Include(o => o.Employee)
                .Where(o => o.Status == OvertimeStatus.Pending)
                .OrderByDescending(o => o.Date)
                .ToListAsync();

            return await MapListWithAttendanceAsync(items);
        }

        public async Task<OvertimeMonthlySummaryDto> GetMonthlySummaryAsync(
            string userIdentifier, int month, int year, bool companyWide = false)
        {
            var query = _uow.OvertimeRequestRepository
                .Query().Where(o => o.Date.Month == month && o.Date.Year == year);

            if (!companyWide)
            {
                var employee = await _uow.EmployeeRepository.GetByIdentifierAsync(userIdentifier);
                if (employee == null) return new OvertimeMonthlySummaryDto { Month = month, Year = year };
                query = query.Where(o => o.EmployeeId == employee.Id);
            }

            var items = await query.ToListAsync();
            var approved = items.Where(o => o.Status == OvertimeStatus.Approved).ToList();

            var compHours = approved.Where(o => o.CompensationType == OvertimeCompensationType.CompensatoryLeave || o.CompensationType == 0).Sum(o => o.RegisteredHours);
            var recHours = approved.Where(o => o.CompensationType == OvertimeCompensationType.RecognitionOnly).Sum(o => o.RegisteredHours);
            var paidHours = approved.Where(o => o.CompensationType == OvertimeCompensationType.Paid).Sum(o => o.RegisteredHours);

            var setting = await _settingService.GetRawSettingsAsync();
            var hoursPerCompDay = setting.HoursPerCompDay > 0 ? setting.HoursPerCompDay : 8.0m;
            var monthlyLimit = setting.MaxMonthlyOtHours > 0 ? setting.MaxMonthlyOtHours : 40.0m;

            return new OvertimeMonthlySummaryDto
            {
                Month = month,
                Year = year,
                TotalApprovedHours = Math.Round(approved.Sum(o => o.RegisteredHours), 2),
                MonthlyLimitHours = monthlyLimit,
                CompensatoryHours = Math.Round(compHours, 2),
                CompensatoryDaysAdded = Math.Round(compHours / hoursPerCompDay, 2),
                RecognitionHours = Math.Round(recHours, 2),
                PaidHours = Math.Round(paidHours, 2),
                PendingCount = items.Count(o => o.Status == OvertimeStatus.Pending)
            };
        }

        public async Task<OvertimeRequestDto> CreateAsync(string userIdentifier, AddOvertimeRequestDto dto)
        {
            Employee? employee = null;
            if (dto.EmployeeId.HasValue && dto.EmployeeId.Value != Guid.Empty)
                employee = await _uow.EmployeeRepository.GetAsync(dto.EmployeeId.Value);
            employee ??= await _uow.EmployeeRepository.GetByIdentifierAsync(userIdentifier);

            if (employee == null)
                throw new KeyNotFoundException("Không tìm thấy hồ sơ nhân viên để đăng ký OT.");

            var hours = dto.RegisteredHours;
            if (dto.StartTime.HasValue && dto.EndTime.HasValue)
            {
                if (dto.EndTime.Value <= dto.StartTime.Value)
                    throw new InvalidOperationException("Giờ kết thúc OT phải lớn hơn giờ bắt đầu.");
                if (hours <= 0)
                    hours = Math.Round((decimal)(dto.EndTime.Value - dto.StartTime.Value).TotalHours, 2);
            }

            if (hours <= 0 || hours > 16)
                throw new InvalidOperationException("Số giờ đăng ký OT phải từ 0.5 đến 16 giờ.");

            var existingOnDate = await _uow.OvertimeRequestRepository.Query()
                .Where(o => o.EmployeeId == employee.Id && o.Date == dto.Date
                         && (o.Status == OvertimeStatus.Pending || o.Status == OvertimeStatus.Approved))
                .ToListAsync();

            if (existingOnDate.Count > 0 && dto.StartTime.HasValue && dto.EndTime.HasValue)
            {
                var overlapped = existingOnDate.Any(o =>
                    o.StartTime.HasValue && o.EndTime.HasValue &&
                    dto.StartTime.Value < o.EndTime.Value && dto.EndTime.Value > o.StartTime.Value);
                if (overlapped)
                    throw new InvalidOperationException("Khung giờ đăng ký OT bị trùng với một đơn OT khác trong cùng ngày.");
            }

            var setting = await _settingService.GetRawSettingsAsync();
            var monthTotalOt = await _uow.OvertimeRequestRepository.Query()
                .Where(o => o.EmployeeId == employee.Id && o.Date.Year == dto.Date.Year && o.Date.Month == dto.Date.Month
                         && (o.Status == OvertimeStatus.Pending || o.Status == OvertimeStatus.Approved))
                .SumAsync(o => (decimal?)o.RegisteredHours) ?? 0m;
            if (setting.MaxMonthlyOtHours > 0 && monthTotalOt + hours > setting.MaxMonthlyOtHours)
                throw new InvalidOperationException($"Vượt quá giới hạn OT tối đa trong tháng ({monthTotalOt:0.##}/{setting.MaxMonthlyOtHours:0.##} giờ).");

            var (otType, multiplier) = ResolveOtRate(dto.OtType, dto.Multiplier, dto.Date);
            if (!dto.Multiplier.HasValue)
                multiplier = otType == OvertimeType.Weekend ? setting.WeekendMultiplier : otType == OvertimeType.Holiday ? setting.HolidayMultiplier : setting.WeekdayMultiplier;
            var compType = setting.AllowEmployeeChooseOtMode ? (dto.CompensationType ?? setting.DefaultOtMode) : setting.DefaultOtMode;

            var entity = new OvertimeRequest
            {
                Id = Guid.NewGuid(),
                EmployeeId = employee.Id,
                EmployeeName = employee.FullName,
                Date = dto.Date,
                StartTime = dto.StartTime,
                EndTime = dto.EndTime,
                RegisteredHours = Math.Round(hours, 2),
                OtType = otType,
                Multiplier = multiplier,
                CompensationType = compType,
                Reason = dto.Reason.Trim(),
                Status = OvertimeStatus.Pending,
                CreatedDate = DateOnly.FromDateTime(DateTime.Today)
            };

            await _uow.OvertimeRequestRepository.AddAsync(entity);
            entity.Employee = employee;
            return (await MapListWithAttendanceAsync(new List<OvertimeRequest> { entity })).First();
        }

        public async Task<OvertimeRequestDto> ApproveAsync(Guid id, string approvedBy, ReviewOvertimeRequestDto? review = null)
        {
            var entity = await _uow.OvertimeRequestRepository.Query()
                .Include(o => o.Employee).FirstOrDefaultAsync(o => o.Id == id);
            if (entity == null) throw new KeyNotFoundException("Không tìm thấy đơn đăng ký OT.");

            var prevCompHours = (entity.Status == OvertimeStatus.Approved && entity.CompensationType == OvertimeCompensationType.CompensatoryLeave)
                ? entity.RegisteredHours : 0m;

            if (review?.ApprovedHours.HasValue == true && review.ApprovedHours.Value >= 0.5m)
                entity.RegisteredHours = Math.Round(review.ApprovedHours.Value, 2);

            if (review?.Multiplier.HasValue == true || review?.OtType.HasValue == true)
            {
                var (otType, multiplier) = ResolveOtRate(review.OtType, review.Multiplier, entity.Date);
                entity.OtType = otType;
                entity.Multiplier = multiplier;
            }

            if (review?.CompensationType.HasValue == true)
                entity.CompensationType = review.CompensationType.Value;
            if (!string.IsNullOrWhiteSpace(review?.ApproverNote))
                entity.ApproverNote = review.ApproverNote.Trim();

            entity.Status = OvertimeStatus.Approved;
            entity.ApprovedBy = approvedBy;

            await _uow.OvertimeRequestRepository.UpdateAsync(entity.Id, entity);

            var newCompHours = entity.CompensationType == OvertimeCompensationType.CompensatoryLeave ? entity.RegisteredHours : 0m;
            if (entity.Employee != null && Math.Abs(newCompHours - prevCompHours) >= 0.01m)
                await CreditCompensatoryLeaveAsync(entity.Employee, entity.Date.Year, newCompHours - prevCompHours);

            await SyncAttendanceOvertimeAsync(entity.EmployeeId, entity.Date);
            return (await MapListWithAttendanceAsync(new List<OvertimeRequest> { entity })).First();
        }

        public async Task<OvertimeRequestDto> RejectAsync(Guid id, string rejectedBy, ReviewOvertimeRequestDto? review = null)
        {
            var entity = await _uow.OvertimeRequestRepository.Query()
                .Include(o => o.Employee).FirstOrDefaultAsync(o => o.Id == id);
            if (entity == null) throw new KeyNotFoundException("Không tìm thấy đơn đăng ký OT.");

            var wasCompApproved = entity.Status == OvertimeStatus.Approved
                && entity.CompensationType == OvertimeCompensationType.CompensatoryLeave;

            entity.Status = OvertimeStatus.Rejected;
            entity.ApprovedBy = rejectedBy;
            if (!string.IsNullOrWhiteSpace(review?.ApproverNote))
                entity.ApproverNote = review.ApproverNote.Trim();

            await _uow.OvertimeRequestRepository.UpdateAsync(entity.Id, entity);

            if (wasCompApproved && entity.Employee != null)
                await CreditCompensatoryLeaveAsync(entity.Employee, entity.Date.Year, -entity.RegisteredHours);

            await SyncAttendanceOvertimeAsync(entity.EmployeeId, entity.Date);
            return (await MapListWithAttendanceAsync(new List<OvertimeRequest> { entity })).First();
        }

        public async Task<OvertimeRequestDto> CancelAsync(Guid id, string userIdentifier)
        {
            var entity = await _uow.OvertimeRequestRepository.Query()
                .Include(o => o.Employee).FirstOrDefaultAsync(o => o.Id == id);
            if (entity == null) throw new KeyNotFoundException("Không tìm thấy đơn đăng ký OT.");

            if (entity.Status != OvertimeStatus.Pending)
                throw new InvalidOperationException("Chỉ có thể hủy đơn OT đang ở trạng thái chờ duyệt.");

            entity.Status = OvertimeStatus.Cancelled;
            await _uow.OvertimeRequestRepository.UpdateAsync(entity.Id, entity);
            return (await MapListWithAttendanceAsync(new List<OvertimeRequest> { entity })).First();
        }
    }
}
