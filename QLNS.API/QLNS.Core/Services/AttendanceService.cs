using AutoMapper;
using Microsoft.EntityFrameworkCore;
using QLNS.Core.Common;
using QLNS.Core.Dto;
using QLNS.Core.Interfaces.IService;
using QLNSCore.Entities;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace QLNS.Core.Services
{
    public class AttendanceService : IAttendanceService
    {
        private readonly IUnitOfWork _uow;
        private readonly IMapper _mapper;
        private readonly ICompanySettingService _settingService;

        public AttendanceService(IUnitOfWork uow, IMapper mapper, ICompanySettingService settingService)
        {
            _uow = uow;
            _mapper = mapper;
            _settingService = settingService;
        }

        private async Task<(TimeSpan Start, TimeSpan End, int BreakMinutes, string ShiftName)> ResolveEmployeeShiftAsync(Employee employee)
        {
            WorkShift? shift = null;
            if (employee.WorkShiftId.HasValue)
            {
                shift = await _uow.WorkShiftRepository.GetAsync(employee.WorkShiftId.Value);
            }
            shift ??= await _uow.WorkShiftRepository.Query()
                .OrderByDescending(s => s.IsDefault)
                .FirstOrDefaultAsync();

            if (shift != null)
            {
                return (shift.StartTime, shift.EndTime, shift.BreakMinutes, shift.Name);
            }
            return (new TimeSpan(8, 30, 0), new TimeSpan(17, 30, 0), 60, "08:30 - 17:30");
        }

        private async Task<decimal> GetApprovedOtHoursAsync(Guid employeeId, DateOnly date)
        {
            return await _uow.OvertimeRequestRepository
                .Query()
                .Where(o => o.EmployeeId == employeeId && o.Date == date && o.Status == OvertimeStatus.Approved)
                .SumAsync(o => (decimal?)o.RegisteredHours) ?? 0m;
        }

        public async Task<IEnumerable<AttendanceDto>> GetAllAsync()
        {
            var items = await _uow.AttendanceRepository
                .Query()
                .Include(a => a.Employee)
                .OrderByDescending(a => a.Date)
                .ToListAsync();
            return _mapper.Map<IReadOnlyList<AttendanceDto>>(items);
        }

        public async Task<PagedResult<AttendanceDto>> GetFilterAsync(int pageIndex, int pageSize, string? search)
        {
            var query = _uow.AttendanceRepository
                .Query()
                .Include(a => a.Employee)
                .AsQueryable();

            if (!string.IsNullOrWhiteSpace(search))
            {
                search = search.Trim().ToLower();
                query = query.Where(a => a.EmployeeName.ToLower().Contains(search));
            }

            return await query
                .OrderByDescending(a => a.Date)
                .ToPagedResultAsync<Attendance, AttendanceDto>(pageIndex, pageSize, _mapper);
        }

        public async Task<AttendanceDto> GetByIdAsync(Guid id)
        {
            var item = await _uow.AttendanceRepository
                .Query()
                .Include(a => a.Employee)
                .FirstOrDefaultAsync(a => a.Id == id);
            if (item == null)
                throw new KeyNotFoundException("Not found attendance");
            return _mapper.Map<AttendanceDto>(item);
        }

        public async Task<AttendanceDto> AddAsync(AddAttendanceDto dto)
        {
            var employee = await _uow.EmployeeRepository.GetAsync(dto.EmployeeId);
            if (employee == null)
                throw new KeyNotFoundException("Employee not found");

            var approvedOt = await GetApprovedOtHoursAsync(dto.EmployeeId, dto.Date);
            var (regHours, otHours, totalHours) = PayrollCalculator.CalculateDailyWorkingHours(dto.CheckIn, dto.CheckOut, approvedOt);

            var entity = _mapper.Map<Attendance>(dto);
            entity.EmployeeName = employee.FullName;
            entity.RegularHours = regHours;
            entity.OvertimeHours = otHours;
            entity.HoursWorked = totalHours;
            entity.ScanCount = dto.CheckOut.HasValue ? 2 : 1;

            await _uow.AttendanceRepository.AddAsync(entity);
            return _mapper.Map<AttendanceDto>(entity);
        }

        public async Task<AttendanceDto> UpdateAsync(Guid id, AddAttendanceDto dto)
        {
            var exist = await _uow.AttendanceRepository.GetAsync(id);
            if (exist == null)
                throw new KeyNotFoundException("Not found attendance");

            var employee = await _uow.EmployeeRepository.GetAsync(dto.EmployeeId);
            if (employee == null)
                throw new KeyNotFoundException("Employee not found");

            var approvedOt = await GetApprovedOtHoursAsync(dto.EmployeeId, dto.Date);
            var (regHours, otHours, totalHours) = PayrollCalculator.CalculateDailyWorkingHours(dto.CheckIn, dto.CheckOut, approvedOt);

            var entity = _mapper.Map<Attendance>(dto);
            entity.EmployeeName = employee.FullName;
            entity.RegularHours = regHours;
            entity.OvertimeHours = otHours;
            entity.HoursWorked = totalHours;
            entity.ScanCount = Math.Max(1, exist.ScanCount);
            entity.Id = id;

            await _uow.AttendanceRepository.UpdateAsync(id, entity);
            return _mapper.Map<AttendanceDto>(entity);
        }

        public async Task<bool> DeleteAsync(Guid id)
        {
            var exist = await _uow.AttendanceRepository.GetAsync(id);
            if (exist == null)
                throw new KeyNotFoundException("Not found attendance");
            await _uow.AttendanceRepository.DeleteAsync(id);
            return true;
        }

        // B1: Đăng ký đặc điểm nhận diện khuôn mặt lần đầu (kèm xác thực người thật chống ảnh điện thoại)
        public async Task<(bool Success, string Message, string? ErrorCode, string? ImageUrl)> RegisterFaceAsync(
            string userIdentifier,
            FaceRegisterDto dto)
        {
            if (!FaceRecognitionHelper.IsValidDescriptor(dto.FaceDescriptor))
            {
                return (false, "Không trích xuất được đặc điểm khuôn mặt hợp lệ. Vui lòng giữ khuôn mặt rõ nét.", "FACE_NOT_DETECTED", null);
            }

            var (isLive, livenessErrorCode, livenessMessage) = FaceRecognitionHelper.VerifyLiveness(
                dto.Liveness,
                dto.FaceDescriptor,
                dto.CapturedImageBase64,
                $"reg:{userIdentifier}");

            if (!isLive)
            {
                return (false, livenessMessage, livenessErrorCode ?? "FACE_SPOOF_PHONE_SCREEN", null);
            }

            var serializedDescriptor = FaceRecognitionHelper.SerializeDescriptor(dto.FaceDescriptor);
            var safePrefix = userIdentifier.Replace("@", "_").Replace(".", "_");
            var imageUrl = await FaceRecognitionHelper.SaveBase64ImageAsync(dto.CapturedImageBase64, "faces", safePrefix);

            var employee = await _uow.EmployeeRepository.GetByIdentifierAsync(userIdentifier);
            if (employee != null)
            {
                employee.FaceEmbedding = serializedDescriptor;
                employee.FaceImageUrl = imageUrl;
                employee.FaceRegisteredAt = DateTime.UtcNow;
                await _uow.EmployeeRepository.UpdateAsync(employee.Id, employee);
            }

            return (true, "Đăng ký nhận diện khuôn mặt thành công.", null, imageUrl);
        }

        // B3 & B4: Đối sánh khuôn mặt gửi lên với dữ liệu DB và ghi nhận chấm công (First-In / Last-Out)
        public async Task<FaceCheckInResultDto> FaceCheckInAsync(
            string userIdentifier,
            FaceCheckInDto dto,
            string? fallbackUserEmbedding = null)
        {
            if (!FaceRecognitionHelper.IsValidDescriptor(dto.CapturedFaceDescriptor))
            {
                return new FaceCheckInResultDto
                {
                    Success = false,
                    ActionType = "Unknown",
                    ErrorCode = "FACE_NOT_DETECTED",
                    Message = "Không phát hiện được khuôn mặt hợp lệ trong khung hình quét."
                };
            }

            var (isLive, livenessErrorCode, livenessMessage) = FaceRecognitionHelper.VerifyLiveness(
                dto.Liveness,
                dto.CapturedFaceDescriptor,
                dto.CapturedImageBase64,
                userIdentifier);

            if (!isLive)
            {
                return new FaceCheckInResultDto
                {
                    Success = false,
                    ActionType = "Unknown",
                    ErrorCode = livenessErrorCode ?? "FACE_SPOOF_PHONE_SCREEN",
                    Message = livenessMessage
                };
            }

            var employee = await _uow.EmployeeRepository.GetByIdentifierAsync(userIdentifier);

            var storedEmbeddingJson = !string.IsNullOrWhiteSpace(employee?.FaceEmbedding)
                ? employee.FaceEmbedding
                : fallbackUserEmbedding;

            var storedDescriptor = FaceRecognitionHelper.DeserializeDescriptor(storedEmbeddingJson);
            if (storedDescriptor == null || !FaceRecognitionHelper.IsValidDescriptor(storedDescriptor))
            {
                return new FaceCheckInResultDto
                {
                    Success = false,
                    ActionType = "Unknown",
                    ErrorCode = "FACE_NOT_REGISTERED",
                    Message = "Tài khoản chưa đăng ký dữ liệu khuôn mặt lần đầu trong hệ thống."
                };
            }

            var (isMatch, distance, similarityPercent) = FaceRecognitionHelper.VerifyFaceMatch(
                storedDescriptor,
                dto.CapturedFaceDescriptor);

            if (!isMatch)
            {
                return new FaceCheckInResultDto
                {
                    Success = false,
                    ActionType = "Unknown",
                    ErrorCode = "FACE_MISMATCH",
                    SimilarityScore = similarityPercent,
                    Message = $"Khuôn mặt không khớp với dữ liệu nhận diện gốc (Độ tương đồng: {similarityPercent}%, Khoảng cách: {distance})."
                };
            }

            if (employee == null)
            {
                return new FaceCheckInResultDto
                {
                    Success = false,
                    ActionType = "Unknown",
                    ErrorCode = "EMPLOYEE_NOT_FOUND",
                    SimilarityScore = similarityPercent,
                    Message = $"Khuôn mặt đã khớp ({similarityPercent}%), nhưng tài khoản '{userIdentifier}' chưa có hồ sơ nhân viên trong danh sách Nhân viên để lưu chấm công."
                };
            }

            var snapshotUrl = await FaceRecognitionHelper.SaveBase64ImageAsync(
                dto.CapturedImageBase64,
                "attendances",
                employee.Code);

            return await RecordCheckInOrOutAsync(employee, snapshotUrl, similarityPercent);
        }

        private async Task<FaceCheckInResultDto> RecordCheckInOrOutAsync(
            Employee employee,
            string? snapshotUrl,
            decimal similarityPercent)
        {
            var today = DateOnly.FromDateTime(DateTime.Today);
            var nowTime = DateTime.Now.TimeOfDay;
            nowTime = new TimeSpan(nowTime.Hours, nowTime.Minutes, nowTime.Seconds);

            var approvedOtHours = await GetApprovedOtHoursAsync(employee.Id, today);
            var setting = await _settingService.GetRawSettingsAsync();
            var (shiftStart, shiftEnd, breakMinutes, shiftName) = await ResolveEmployeeShiftAsync(employee);
            var lateDeadline = shiftStart.Add(TimeSpan.FromMinutes(Math.Max(0, setting.LateGraceMinutes)));

            var existingAttendance = await _uow.AttendanceRepository.Query()
                .FirstOrDefaultAsync(a => a.EmployeeId == employee.Id && a.Date == today);

            if (existingAttendance == null)
            {
                var isLate = nowTime > lateDeadline;
                var attendance = new Attendance
                {
                    Id = Guid.NewGuid(),
                    EmployeeId = employee.Id,
                    EmployeeName = employee.FullName,
                    Date = today,
                    CheckIn = nowTime,
                    CheckOut = null,
                    RegularHours = 0m,
                    OvertimeHours = approvedOtHours,
                    HoursWorked = approvedOtHours,
                    ScanCount = 1,
                    Status = isLate ? AttendanceStatus.Late : AttendanceStatus.Present,
                    FaceSnapshotUrl = snapshotUrl,
                    SimilarityScore = similarityPercent
                };

                await _uow.AttendanceRepository.AddAsync(attendance);

                return new FaceCheckInResultDto
                {
                    Success = true,
                    ActionType = "CheckIn",
                    Message = isLate
                        ? $"Chấm công lần đầu (VÀO) lúc {nowTime:hh\\:mm\\:ss} (Muộn sau {lateDeadline:hh\\:mm} - Ca {shiftName} - Khớp {similarityPercent}%)."
                        : $"Chấm công lần đầu (VÀO) lúc {nowTime:hh\\:mm\\:ss} (Đúng giờ ca {shiftName} - Ân hạn {setting.LateGraceMinutes}p - Khớp {similarityPercent}%).",
                    EmployeeName = employee.FullName,
                    Date = today,
                    Time = nowTime,
                    FirstCheckIn = nowTime,
                    LastCheckOut = null,
                    RegularHours = 0m,
                    OvertimeHours = approvedOtHours,
                    HoursWorked = approvedOtHours,
                    ScanCount = 1,
                    SimilarityScore = similarityPercent,
                    SnapshotUrl = snapshotUrl
                };
            }
            else
            {
                // Giữ nguyên lần quét đầu tiên làm CheckIn, chỉ cập nhật lần quét cuối cùng làm CheckOut
                if (!existingAttendance.CheckIn.HasValue)
                {
                    existingAttendance.CheckIn = nowTime;
                }
                existingAttendance.CheckOut = nowTime;
                existingAttendance.ScanCount = Math.Max(1, existingAttendance.ScanCount) + 1;

                var (regHours, otHours, totalHours) = PayrollCalculator.CalculateDailyWorkingHours(
                    existingAttendance.CheckIn,
                    existingAttendance.CheckOut,
                    approvedOtHours,
                    shiftStart,
                    shiftEnd,
                    setting.LateGraceMinutes,
                    breakMinutes);

                existingAttendance.RegularHours = regHours;
                existingAttendance.OvertimeHours = otHours;
                existingAttendance.HoursWorked = totalHours;

                if (!string.IsNullOrEmpty(snapshotUrl))
                {
                    existingAttendance.FaceSnapshotUrl = snapshotUrl;
                }
                existingAttendance.SimilarityScore = similarityPercent;

                await _uow.AttendanceRepository.UpdateAsync(existingAttendance.Id, existingAttendance);

                return new FaceCheckInResultDto
                {
                    Success = true,
                    ActionType = "CheckOut",
                    Message = $"Cập nhật chấm công lần cuối (#{existingAttendance.ScanCount}) lúc {nowTime:hh\\:mm\\:ss}. Hành chính: {regHours:F2}h | OT đã duyệt: {otHours:F2}h | Tổng: {totalHours:F2}h.",
                    EmployeeName = employee.FullName,
                    Date = today,
                    Time = nowTime,
                    FirstCheckIn = existingAttendance.CheckIn,
                    LastCheckOut = existingAttendance.CheckOut,
                    RegularHours = regHours,
                    OvertimeHours = otHours,
                    HoursWorked = totalHours,
                    ScanCount = existingAttendance.ScanCount,
                    SimilarityScore = similarityPercent,
                    SnapshotUrl = snapshotUrl
                };
            }
        }

        public async Task<IEnumerable<AttendanceDto>> GetMyAttendanceAsync(string userIdentifier, int month, int year)
        {
            var employee = await _uow.EmployeeRepository.GetByIdentifierAsync(userIdentifier);
            if (employee == null)
                throw new KeyNotFoundException("Không tìm thấy nhân viên.");

            var list = await _uow.AttendanceRepository.Query()
                .Where(a => a.EmployeeId == employee.Id && a.Date.Month == month && a.Date.Year == year)
                .OrderByDescending(a => a.Date)
                .ToListAsync();

            return _mapper.Map<IReadOnlyList<AttendanceDto>>(list);
        }
    }
}
