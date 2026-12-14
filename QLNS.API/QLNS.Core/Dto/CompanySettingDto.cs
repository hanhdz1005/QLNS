using QLNSCore.Entities;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace QLNS.Core.Dto
{
    public class CompanySettingDto
    {
        public Guid Id { get; set; }
        public OvertimeCompensationType DefaultOtMode { get; set; }
        public bool AllowEmployeeChooseOtMode { get; set; }
        public bool AllowApproverOverrideOtMode { get; set; }
        public decimal MaxMonthlyOtHours { get; set; }
        public decimal HoursPerCompDay { get; set; }
        public decimal WeekdayMultiplier { get; set; }
        public decimal WeekendMultiplier { get; set; }
        public decimal HolidayMultiplier { get; set; }
        public List<int> CustomOtRates { get; set; } = new();
        public decimal MonthlyPaidLeaveDays { get; set; }
        public decimal UnpaidLeavePenaltyAmount { get; set; }
        public int LateGraceMinutes { get; set; }
        public DateTime UpdatedAt { get; set; }
    }

    public class UpdateCompanySettingDto
    {
        public OvertimeCompensationType? DefaultOtMode { get; set; }
        public bool? AllowEmployeeChooseOtMode { get; set; }
        public bool? AllowApproverOverrideOtMode { get; set; }
        public decimal? MaxMonthlyOtHours { get; set; }
        public decimal? HoursPerCompDay { get; set; }
        public decimal? WeekdayMultiplier { get; set; }
        public decimal? WeekendMultiplier { get; set; }
        public decimal? HolidayMultiplier { get; set; }
        public List<int>? CustomOtRates { get; set; }
        public decimal? MonthlyPaidLeaveDays { get; set; }
        public decimal? UnpaidLeavePenaltyAmount { get; set; }
        public int? LateGraceMinutes { get; set; }
    }

    public class WorkShiftDto
    {
        public Guid Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public TimeSpan StartTime { get; set; }
        public TimeSpan EndTime { get; set; }
        public int BreakMinutes { get; set; }
        public bool IsDefault { get; set; }
        public int EmployeeCount { get; set; }
    }

    public class SaveWorkShiftDto
    {
        [Required]
        [StringLength(120, MinimumLength = 2)]
        public string Name { get; set; } = string.Empty;

        [Required]
        public TimeSpan StartTime { get; set; }

        [Required]
        public TimeSpan EndTime { get; set; }

        [Range(0, 240)]
        public int BreakMinutes { get; set; } = 60;

        public bool IsDefault { get; set; } = false;
    }

    public class ChangePasswordDto
    {
        [Required]
        public string CurrentPassword { get; set; } = string.Empty;

        [Required]
        [MinLength(6)]
        public string NewPassword { get; set; } = string.Empty;

        [Required]
        public string ConfirmPassword { get; set; } = string.Empty;
    }

    public class ExcelImportResultDto
    {
        public int ImportedCount { get; set; }
        public int SkippedCount { get; set; }
        public List<string> Errors { get; set; } = new();
    }
}
