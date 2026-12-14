using Microsoft.EntityFrameworkCore;
using QLNS.Core.Dto;
using QLNS.Core.Interfaces;
using QLNS.Core.Interfaces.IService;
using QLNSCore.Entities;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;

namespace QLNS.Core.Services
{
    public class CompanySettingService : ICompanySettingService
    {
        private readonly IUnitOfWork _uow;

        public CompanySettingService(IUnitOfWork uow)
        {
            _uow = uow;
        }

        public async Task<CompanySetting> GetRawSettingsAsync()
        {
            var setting = await _uow.CompanySettingRepository.Query().FirstOrDefaultAsync();
            if (setting != null) return setting;

            setting = new CompanySetting
            {
                Id = Guid.NewGuid(),
                DefaultOtMode = OvertimeCompensationType.CompensatoryLeave,
                AllowEmployeeChooseOtMode = false,
                AllowApproverOverrideOtMode = true,
                MaxMonthlyOtHours = 40m,
                HoursPerCompDay = 8m,
                WeekdayMultiplier = 1.00m,
                WeekendMultiplier = 1.50m,
                HolidayMultiplier = 2.00m,
                CustomOtRatesJson = "[]",
                MonthlyPaidLeaveDays = 1.0m,
                UnpaidLeavePenaltyAmount = 200000m,
                LateGraceMinutes = 15,
                UpdatedAt = DateTime.UtcNow
            };
            await _uow.CompanySettingRepository.AddAsync(setting);
            return setting;
        }

        public async Task<CompanySettingDto> GetSettingsAsync()
        {
            var setting = await GetRawSettingsAsync();
            return MapToDto(setting);
        }

        public async Task<CompanySettingDto> UpdateSettingsAsync(UpdateCompanySettingDto dto)
        {
            var setting = await GetRawSettingsAsync();

            if (dto.DefaultOtMode.HasValue)
                setting.DefaultOtMode = dto.DefaultOtMode.Value;
            if (dto.AllowEmployeeChooseOtMode.HasValue)
                setting.AllowEmployeeChooseOtMode = dto.AllowEmployeeChooseOtMode.Value;
            if (dto.AllowApproverOverrideOtMode.HasValue)
                setting.AllowApproverOverrideOtMode = dto.AllowApproverOverrideOtMode.Value;

            if (dto.MaxMonthlyOtHours.HasValue)
            {
                if (dto.MaxMonthlyOtHours.Value < 1 || dto.MaxMonthlyOtHours.Value > 200)
                    throw new InvalidOperationException("Giới hạn giờ OT/tháng phải từ 1 đến 200 giờ.");
                setting.MaxMonthlyOtHours = dto.MaxMonthlyOtHours.Value;
            }

            if (dto.HoursPerCompDay.HasValue)
            {
                if (dto.HoursPerCompDay.Value < 1 || dto.HoursPerCompDay.Value > 24)
                    throw new InvalidOperationException("Số giờ quy đổi 1 ngày nghỉ bù phải từ 1 đến 24 giờ.");
                setting.HoursPerCompDay = dto.HoursPerCompDay.Value;
            }

            if (dto.WeekdayMultiplier.HasValue)
                setting.WeekdayMultiplier = Math.Clamp(dto.WeekdayMultiplier.Value, 0.5m, 5.0m);
            if (dto.WeekendMultiplier.HasValue)
                setting.WeekendMultiplier = Math.Clamp(dto.WeekendMultiplier.Value, 0.5m, 5.0m);
            if (dto.HolidayMultiplier.HasValue)
                setting.HolidayMultiplier = Math.Clamp(dto.HolidayMultiplier.Value, 0.5m, 5.0m);

            if (dto.CustomOtRates != null)
            {
                var cleaned = dto.CustomOtRates
                    .Where(r => r >= 50 && r <= 500 && r != 100 && r != 150 && r != 200)
                    .Distinct()
                    .OrderBy(r => r)
                    .ToList();
                setting.CustomOtRatesJson = JsonSerializer.Serialize(cleaned);
            }

            if (dto.MonthlyPaidLeaveDays.HasValue)
            {
                if (dto.MonthlyPaidLeaveDays.Value < 0 || dto.MonthlyPaidLeaveDays.Value > 15)
                    throw new InvalidOperationException("Số ngày phép có lương mỗi tháng phải từ 0 đến 15 ngày.");
                setting.MonthlyPaidLeaveDays = dto.MonthlyPaidLeaveDays.Value;
            }

            if (dto.UnpaidLeavePenaltyAmount.HasValue)
            {
                if (dto.UnpaidLeavePenaltyAmount.Value < 0)
                    throw new InvalidOperationException("Mức phạt nghỉ không lương không được âm.");
                setting.UnpaidLeavePenaltyAmount = dto.UnpaidLeavePenaltyAmount.Value;
            }

            if (dto.LateGraceMinutes.HasValue)
            {
                if (dto.LateGraceMinutes.Value < 0 || dto.LateGraceMinutes.Value > 120)
                    throw new InvalidOperationException("Thời gian ân hạn chấm công phải từ 0 đến 120 phút.");
                setting.LateGraceMinutes = dto.LateGraceMinutes.Value;
            }

            setting.UpdatedAt = DateTime.UtcNow;
            await _uow.CompanySettingRepository.UpdateAsync(setting.Id, setting);
            return MapToDto(setting);
        }

        public async Task<IReadOnlyList<WorkShiftDto>> GetShiftsAsync()
        {
            var shifts = await _uow.WorkShiftRepository
                .Query()
                .Include(s => s.Employees)
                .OrderByDescending(s => s.IsDefault)
                .ThenBy(s => s.StartTime)
                .ToListAsync();

            return shifts.Select(s => new WorkShiftDto
            {
                Id = s.Id,
                Name = s.Name,
                StartTime = s.StartTime,
                EndTime = s.EndTime,
                BreakMinutes = s.BreakMinutes,
                IsDefault = s.IsDefault,
                EmployeeCount = s.Employees?.Count ?? 0
            }).ToList();
        }

        public async Task<WorkShiftDto> AddShiftAsync(SaveWorkShiftDto dto)
        {
            if (dto.EndTime <= dto.StartTime)
                throw new InvalidOperationException("Giờ kết thúc ca phải lớn hơn giờ bắt đầu ca.");

            if (dto.IsDefault)
            {
                await ClearDefaultShiftAsync();
            }

            var entity = new WorkShift
            {
                Id = Guid.NewGuid(),
                Name = dto.Name.Trim(),
                StartTime = dto.StartTime,
                EndTime = dto.EndTime,
                BreakMinutes = dto.BreakMinutes,
                IsDefault = dto.IsDefault,
                CreatedDate = DateTime.UtcNow
            };

            await _uow.WorkShiftRepository.AddAsync(entity);
            return new WorkShiftDto
            {
                Id = entity.Id,
                Name = entity.Name,
                StartTime = entity.StartTime,
                EndTime = entity.EndTime,
                BreakMinutes = entity.BreakMinutes,
                IsDefault = entity.IsDefault,
                EmployeeCount = 0
            };
        }

        public async Task<WorkShiftDto> UpdateShiftAsync(Guid id, SaveWorkShiftDto dto)
        {
            var exist = await _uow.WorkShiftRepository.GetAsync(id);
            if (exist == null)
                throw new KeyNotFoundException("Không tìm thấy ca làm việc.");

            if (dto.EndTime <= dto.StartTime)
                throw new InvalidOperationException("Giờ kết thúc ca phải lớn hơn giờ bắt đầu ca.");

            if (dto.IsDefault && !exist.IsDefault)
            {
                await ClearDefaultShiftAsync(id);
            }

            exist.Name = dto.Name.Trim();
            exist.StartTime = dto.StartTime;
            exist.EndTime = dto.EndTime;
            exist.BreakMinutes = dto.BreakMinutes;
            exist.IsDefault = dto.IsDefault;

            await _uow.WorkShiftRepository.UpdateAsync(id, exist);
            var empCount = await _uow.EmployeeRepository.Query().CountAsync(e => e.WorkShiftId == id);
            return new WorkShiftDto
            {
                Id = exist.Id,
                Name = exist.Name,
                StartTime = exist.StartTime,
                EndTime = exist.EndTime,
                BreakMinutes = exist.BreakMinutes,
                IsDefault = exist.IsDefault,
                EmployeeCount = empCount
            };
        }

        public async Task<bool> DeleteShiftAsync(Guid id)
        {
            var exist = await _uow.WorkShiftRepository.GetAsync(id);
            if (exist == null)
                throw new KeyNotFoundException("Không tìm thấy ca làm việc.");

            var totalShifts = await _uow.WorkShiftRepository.Query().CountAsync();
            if (totalShifts <= 1)
                throw new InvalidOperationException("Phải giữ lại ít nhất 1 ca làm việc trong hệ thống.");

            await _uow.WorkShiftRepository.DeleteAsync(id);
            return true;
        }

        private async Task ClearDefaultShiftAsync(Guid? excludeId = null)
        {
            var defaults = await _uow.WorkShiftRepository.Query()
                .Where(s => s.IsDefault && (!excludeId.HasValue || s.Id != excludeId.Value))
                .ToListAsync();
            foreach (var s in defaults)
            {
                s.IsDefault = false;
                await _uow.WorkShiftRepository.UpdateAsync(s.Id, s);
            }
        }

        private static CompanySettingDto MapToDto(CompanySetting s)
        {
            List<int> rates;
            try
            {
                rates = JsonSerializer.Deserialize<List<int>>(s.CustomOtRatesJson) ?? new List<int>();
            }
            catch
            {
                rates = new List<int>();
            }

            return new CompanySettingDto
            {
                Id = s.Id,
                DefaultOtMode = s.DefaultOtMode,
                AllowEmployeeChooseOtMode = s.AllowEmployeeChooseOtMode,
                AllowApproverOverrideOtMode = s.AllowApproverOverrideOtMode,
                MaxMonthlyOtHours = s.MaxMonthlyOtHours,
                HoursPerCompDay = s.HoursPerCompDay,
                WeekdayMultiplier = s.WeekdayMultiplier,
                WeekendMultiplier = s.WeekendMultiplier,
                HolidayMultiplier = s.HolidayMultiplier,
                CustomOtRates = rates,
                MonthlyPaidLeaveDays = s.MonthlyPaidLeaveDays,
                UnpaidLeavePenaltyAmount = s.UnpaidLeavePenaltyAmount,
                LateGraceMinutes = s.LateGraceMinutes,
                UpdatedAt = s.UpdatedAt
            };
        }
    }
}
