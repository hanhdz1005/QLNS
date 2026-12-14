using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations.Schema;

namespace QLNSCore.Entities
{
    public class CompanySetting : BaseEntity<Guid>
    {
        // Overtime (OT) Policy
        public OvertimeCompensationType DefaultOtMode { get; set; } = OvertimeCompensationType.CompensatoryLeave;
        public bool AllowEmployeeChooseOtMode { get; set; } = false;
        public bool AllowApproverOverrideOtMode { get; set; } = true;

        [Column(TypeName = "decimal(5,2)")]
        public decimal MaxMonthlyOtHours { get; set; } = 40m;

        [Column(TypeName = "decimal(5,2)")]
        public decimal HoursPerCompDay { get; set; } = 8m;

        [Column(TypeName = "decimal(5,2)")]
        public decimal WeekdayMultiplier { get; set; } = 1.00m;

        [Column(TypeName = "decimal(5,2)")]
        public decimal WeekendMultiplier { get; set; } = 1.50m;

        [Column(TypeName = "decimal(5,2)")]
        public decimal HolidayMultiplier { get; set; } = 2.00m;

        // JSON array of custom OT percentage rates (e.g. "[125,175,300]")
        public string CustomOtRatesJson { get; set; } = "[]";

        // Leave & Unpaid Leave Penalty Policy
        [Column(TypeName = "decimal(5,2)")]
        public decimal MonthlyPaidLeaveDays { get; set; } = 1.0m;

        [Column(TypeName = "decimal(18,2)")]
        public decimal UnpaidLeavePenaltyAmount { get; set; } = 200000m;

        // Attendance Grace Policy (minutes allowed after shift start still counted as on-time)
        public int LateGraceMinutes { get; set; } = 15;

        public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
    }

    public class WorkShift : BaseEntity<Guid>
    {
        public string Name { get; set; } = string.Empty;
        public TimeSpan StartTime { get; set; } = new TimeSpan(8, 30, 0);
        public TimeSpan EndTime { get; set; } = new TimeSpan(17, 30, 0);
        public int BreakMinutes { get; set; } = 60;
        public bool IsDefault { get; set; } = false;
        public DateTime CreatedDate { get; set; } = DateTime.UtcNow;

        public ICollection<Employee> Employees { get; set; } = new List<Employee>();
    }
}
