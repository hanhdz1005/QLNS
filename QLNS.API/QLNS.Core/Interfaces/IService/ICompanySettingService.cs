using QLNS.Core.Dto;
using QLNSCore.Entities;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace QLNS.Core.Interfaces.IService
{
    public interface ICompanySettingService
    {
        Task<CompanySetting> GetRawSettingsAsync();
        Task<CompanySettingDto> GetSettingsAsync();
        Task<CompanySettingDto> UpdateSettingsAsync(UpdateCompanySettingDto dto);
        Task<IReadOnlyList<WorkShiftDto>> GetShiftsAsync();
        Task<WorkShiftDto> AddShiftAsync(SaveWorkShiftDto dto);
        Task<WorkShiftDto> UpdateShiftAsync(Guid id, SaveWorkShiftDto dto);
        Task<bool> DeleteShiftAsync(Guid id);
    }
}
