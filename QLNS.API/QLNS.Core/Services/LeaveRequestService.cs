using AutoMapper;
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
    public class LeaveRequestService : ILeaveRequestService
    {
        private readonly IUnitOfWork _uow;
        private readonly IMapper _mapper;
        private readonly ICompanySettingService _settingService;

        public LeaveRequestService(
            IUnitOfWork uow,
            IMapper mapper,
            ICompanySettingService settingService)
        {
            _uow = uow;
            _mapper = mapper;
            _settingService = settingService;
        }

        public async Task<IEnumerable<LeaveRequestDto>> GetAllAsync()
        {
            var items = await _uow.LeaveRequestRepository
                .Query()
                .Include(l => l.Employee)
                .OrderByDescending(l => l.FromDate)
                .ToListAsync();
            return _mapper.Map<IReadOnlyList<LeaveRequestDto>>(items);
        }

        public async Task<PagedResult<LeaveRequestDto>> GetFilterAsync(
            int pageIndex,
            int pageSize,
            string? search,
            string? userIdentifier = null,
            bool departmentScopeOnly = false)
        {
            var query = _uow.LeaveRequestRepository
                .Query()
                .Include(l => l.Employee)
                .AsQueryable();

            if (!string.IsNullOrWhiteSpace(userIdentifier))
            {
                var employee = await _uow.EmployeeRepository.GetByIdentifierAsync(userIdentifier);
                if (employee == null)
                {
                    query = query.Where(_ => false);
                }
                else if (departmentScopeOnly)
                {
                    var managedDeptIds = await _uow.DepartmentRepository.Query()
                        .Where(d => d.ManagerEmployeeId == employee.Id)
                        .Select(d => d.Id)
                        .ToListAsync();

                    if (managedDeptIds.Count == 0)
                    {
                        query = query.Where(_ => false);
                    }
                    else
                    {
                        query = query.Where(l =>
                            l.Employee != null
                            && managedDeptIds.Contains(l.Employee.DepartmentId));
                    }
                }
                else
                {
                    query = query.Where(l => l.EmployeeId == employee.Id);
                }
            }

            if (!string.IsNullOrWhiteSpace(search))
            {
                search = search.Trim().ToLower();
                query = query.Where(l => l.EmployeeName.ToLower().Contains(search));
            }

            return await query
                .OrderByDescending(l => l.FromDate)
                .ToPagedResultAsync<LeaveRequest, LeaveRequestDto>(pageIndex, pageSize, _mapper);
        }

        public async Task<LeaveRequestDto> GetByIdAsync(Guid id)
        {
            var item = await _uow.LeaveRequestRepository
                .Query()
                .Include(l => l.Employee)
                .FirstOrDefaultAsync(l => l.Id == id);
            if (item == null)
                throw new KeyNotFoundException("Not found leave request");
            return _mapper.Map<LeaveRequestDto>(item);
        }

        private static decimal CountDaysInMonth(DateOnly from, DateOnly to, int year, int month)
        {
            var monthStart = new DateOnly(year, month, 1);
            var monthEnd = new DateOnly(year, month, DateTime.DaysInMonth(year, month));
            var start = from > monthStart ? from : monthStart;
            var end = to < monthEnd ? to : monthEnd;
            if (start > end) return 0m;

            decimal days = 0m;
            for (var d = start; d <= end; d = d.AddDays(1))
            {
                if (d.DayOfWeek != DayOfWeek.Sunday)
                    days += 1m;
            }
            return days > 0 ? days : 1m;
        }

        private async Task ValidateLeaveRequestAsync(AddLeaveRequestDto dto, Guid? excludeRequestId = null)
        {
            if (dto.ToDate < dto.FromDate)
                throw new InvalidOperationException("Ngày kết thúc phải lớn hơn hoặc bằng ngày bắt đầu.");

            // Chỉ cho phép 2 loại: Nghỉ phép có lương (AnnualLeave) & Nghỉ phép không lương (UnpaidLeave)
            if (dto.LeaveType != LeaveType.AnnualLeave && dto.LeaveType != LeaveType.UnpaidLeave)
                throw new InvalidOperationException("Loại nghỉ phép không hợp lệ. Chỉ hỗ trợ Nghỉ phép có lương và Nghỉ phép không lương.");

            if (dto.LeaveType == LeaveType.AnnualLeave)
            {
                var setting = await _settingService.GetRawSettingsAsync();
                var monthlyLimit = setting.MonthlyPaidLeaveDays;

                var existingPaidLeaves = await _uow.LeaveRequestRepository.Query()
                    .Where(l => l.EmployeeId == dto.EmployeeId
                             && l.LeaveType == LeaveType.AnnualLeave
                             && (l.Status == LeaveStatus.Pending || l.Status == LeaveStatus.Approved)
                             && (!excludeRequestId.HasValue || l.Id != excludeRequestId.Value))
                    .ToListAsync();

                // Kiểm tra từng tháng nằm trong khoảng [FromDate, ToDate]
                var cursor = new DateOnly(dto.FromDate.Year, dto.FromDate.Month, 1);
                var endMonth = new DateOnly(dto.ToDate.Year, dto.ToDate.Month, 1);

                while (cursor <= endMonth)
                {
                    var reqDays = CountDaysInMonth(dto.FromDate, dto.ToDate, cursor.Year, cursor.Month);
                    var usedDays = existingPaidLeaves.Sum(l => CountDaysInMonth(l.FromDate, l.ToDate, cursor.Year, cursor.Month));

                    if (usedDays + reqDays > monthlyLimit)
                    {
                        throw new InvalidOperationException(
                            $"Đã hết số ngày nghỉ phép có lương trong tháng {cursor.Month:D2}/{cursor.Year} " +
                            $"(đã dùng/đăng ký {usedDays:0.##}/{monthlyLimit:0.##} ngày, yêu cầu thêm {reqDays:0.##} ngày). " +
                            "Vui lòng chọn loại Nghỉ phép không lương!");
                    }

                    cursor = cursor.AddMonths(1);
                }
            }
        }

        public async Task<LeaveRequestDto> AddAsync(AddLeaveRequestDto dto)
        {
            var employee = await _uow.EmployeeRepository.GetAsync(dto.EmployeeId);
            if (employee == null)
                throw new KeyNotFoundException("Employee not found");

            await ValidateLeaveRequestAsync(dto);

            var entity = new LeaveRequest
            {
                Id = Guid.NewGuid(),
                EmployeeId = dto.EmployeeId,
                EmployeeName = employee.FullName,
                FromDate = dto.FromDate,
                ToDate = dto.ToDate,
                Reason = dto.Reason,
                LeaveType = dto.LeaveType,
                Status = LeaveStatus.Pending,
                CreatedDate = DateOnly.FromDateTime(DateTime.Now)
            };

            await _uow.LeaveRequestRepository.AddAsync(entity);
            return _mapper.Map<LeaveRequestDto>(entity);
        }

        public async Task<LeaveRequestDto> UpdateAsync(Guid id, AddLeaveRequestDto dto)
        {
            var exist = await _uow.LeaveRequestRepository.GetAsync(id);
            if (exist == null)
                throw new KeyNotFoundException("Not found leave request");

            var employee = await _uow.EmployeeRepository.GetAsync(dto.EmployeeId);
            if (employee == null)
                throw new KeyNotFoundException("Employee not found");

            await ValidateLeaveRequestAsync(dto, id);

            var entity = _mapper.Map<LeaveRequest>(dto);
            entity.EmployeeName = employee.FullName;
            entity.Id = id;
            await _uow.LeaveRequestRepository.UpdateAsync(id, entity);
            return _mapper.Map<LeaveRequestDto>(entity);
        }

        public async Task<bool> DeleteAsync(Guid id)
        {
            var exist = await _uow.LeaveRequestRepository.GetAsync(id);
            if (exist == null)
                throw new KeyNotFoundException("Not found leave request");
            await _uow.LeaveRequestRepository.DeleteAsync(id);
            return true;
        }
    }
}
