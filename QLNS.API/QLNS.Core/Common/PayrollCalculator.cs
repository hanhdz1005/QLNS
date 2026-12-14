using QLNSCore.Entities;
using System;
using System.Collections.Generic;
using System.Linq;

namespace QLNS.Core.Common
{
    public class PayrollCalculationResult
    {
        public decimal BaseSalary { get; set; }
        public int StandardWorkingDays { get; set; }
        public decimal ActualWorkDays { get; set; }
        public decimal PaidLeaveDays { get; set; }
        public decimal TotalPaidDays { get; set; }
        public decimal ActualBasicSalary { get; set; }
        public decimal Allowance { get; set; }
        public decimal OvertimeHours { get; set; }
        public decimal OvertimePay { get; set; }
        public decimal TotalBonus { get; set; }
        public decimal TotalPenalty { get; set; }
        public decimal GrossSalary { get; set; }
        public decimal Insurance { get; set; } // BHXH 8% + BHYT 1.5% + BHTN 1% = 10.5%
        public decimal TaxableIncome { get; set; }
        public decimal PersonalIncomeTax { get; set; }
        public decimal NetSalary { get; set; }
    }

    public static class PayrollCalculator
    {
        // Giảm trừ gia cảnh bản thân theo Luật Thuế TNCN Việt Nam hiện hành: 11,000,000 VND / tháng
        public const decimal PersonalRelief = 11000000m;
        // Giảm trừ gia cảnh cho mỗi người phụ thuộc: 4,400,000 VND / tháng
        public const decimal DependentRelief = 4400000m;

        // Tỷ lệ trích đóng bảo hiểm của người lao động: BHXH 8%, BHYT 1.5%, BHTN 1% => 10.5%
        public const decimal EmployeeSocialInsuranceRate = 0.08m;
        public const decimal EmployeeHealthInsuranceRate = 0.015m;
        public const decimal EmployeeUnemploymentInsuranceRate = 0.01m;
        public const decimal TotalInsuranceRate = EmployeeSocialInsuranceRate + EmployeeHealthInsuranceRate + EmployeeUnemploymentInsuranceRate; // 10.5%

        /// <summary>
        /// Tính số ngày làm việc chuẩn trong tháng (mặc định loại trừ các ngày Chủ nhật, tương đương làm Thứ 2 - Thứ 7, ~26 ngày).
        /// Nếu excludeSaturday = true thì loại trừ cả Thứ 7 và Chủ nhật (~22 ngày công chuẩn).
        /// </summary>
        public static int CalculateStandardWorkingDays(int year, int month, bool excludeSaturday = false)
        {
            var daysInMonth = DateTime.DaysInMonth(year, month);
            var workingDays = 0;

            for (int day = 1; day <= daysInMonth; day++)
            {
                var date = new DateTime(year, month, day);
                if (date.DayOfWeek == DayOfWeek.Sunday)
                    continue;

                if (excludeSaturday && date.DayOfWeek == DayOfWeek.Saturday)
                    continue;

                workingDays++;
            }

            return workingDays > 0 ? workingDays : 26;
        }

        /// <summary>
        /// Tính số ngày nghỉ phép có lương (Approved Leave) trong tháng (loại trừ Chủ nhật).
        /// </summary>
        public static decimal CalculatePaidLeaveDays(IEnumerable<LeaveRequest> approvedLeaves, int year, int month)
        {
            var paidDays = 0m;
            var monthStart = new DateOnly(year, month, 1);
            var monthEnd = new DateOnly(year, month, DateTime.DaysInMonth(year, month));

            foreach (var leave in approvedLeaves)
            {
                var from = leave.FromDate < monthStart ? monthStart : leave.FromDate;
                var to = leave.ToDate > monthEnd ? monthEnd : leave.ToDate;

                if (from > to) continue;

                var curr = from;
                while (curr <= to)
                {
                    var dt = curr.ToDateTime(TimeOnly.MinValue);
                    if (dt.DayOfWeek != DayOfWeek.Sunday)
                    {
                        paidDays += 1.0m;
                    }
                    curr = curr.AddDays(1);
                }
            }

            return paidDays;
        }

        /// <summary>
        /// Tính giờ công hành chính theo ca làm việc & số phút ân hạn chấm công của công ty,
        /// cộng thêm đúng số giờ OT đã đăng ký & được phê duyệt.
        /// </summary>
        public static (decimal RegularHours, decimal OvertimeHours, decimal TotalHours) CalculateDailyWorkingHours(
            TimeSpan? firstCheckIn,
            TimeSpan? lastCheckOut,
            decimal approvedOtHours,
            TimeSpan? shiftStart = null,
            TimeSpan? shiftEnd = null,
            int lateGraceMinutes = 15,
            int breakMinutes = 60)
        {
            var validOt = Math.Round(Math.Max(0m, approvedOtHours), 2);

            if (!firstCheckIn.HasValue || !lastCheckOut.HasValue || lastCheckOut.Value <= firstCheckIn.Value)
            {
                return (0m, validOt, validOt);
            }

            var sStart = shiftStart ?? new TimeSpan(8, 30, 0);
            var sEnd = shiftEnd ?? new TimeSpan(17, 30, 0);
            if (sEnd <= sStart)
            {
                sStart = new TimeSpan(8, 30, 0);
                sEnd = new TimeSpan(17, 30, 0);
            }

            var inTime = firstCheckIn.Value;
            var outTime = lastCheckOut.Value;
            var graceDeadline = sStart.Add(TimeSpan.FromMinutes(Math.Max(0, lateGraceMinutes)));

            // Nếu check-in nằm trong khoảng ân hạn sau giờ bắt đầu ca -> tính đúng từ giờ bắt đầu ca
            var effectiveIn = inTime <= graceDeadline ? sStart : inTime;
            var clampedIn = effectiveIn > sStart ? effectiveIn : sStart;
            var clampedOut = outTime < sEnd ? outTime : sEnd;

            decimal regularHours = 0m;
            if (clampedOut > clampedIn)
            {
                var rawMinutes = (clampedOut - clampedIn).TotalMinutes;
                var breakDeduction = rawMinutes > 300 ? Math.Max(0, breakMinutes) : 0;
                var netMinutes = Math.Max(0, rawMinutes - breakDeduction);
                var maxShiftHours = Math.Max(1.0m, Math.Round((decimal)((sEnd - sStart).TotalMinutes - Math.Max(0, breakMinutes)) / 60m, 2));
                regularHours = Math.Min(maxShiftHours, Math.Round((decimal)(netMinutes / 60.0), 2));
            }

            var totalHours = Math.Round(regularHours + validOt, 2);
            return (regularHours, validOt, totalHours);
        }

        /// <summary>
        /// Phân tích dữ liệu chấm công: số ngày công hành chính thực tế, giờ OT đã duyệt và tiền OT (chỉ tính tiền cho đơn Paid).
        /// </summary>
        public static (decimal ActualWorkDays, decimal OtHours, decimal OtPay, decimal NonTaxableOtPay) CalculateAttendanceDetails(
            IEnumerable<Attendance> attendances,
            decimal baseSalary,
            int standardWorkingDays,
            IEnumerable<OvertimeRequest>? approvedOts = null,
            bool includeOvertimePay = true)
        {
            var actualWorkDays = 0m;
            var totalOtHours = 0m;

            var hourlyRate = standardWorkingDays > 0
                ? baseSalary / (standardWorkingDays * 8.0m)
                : 0m;

            foreach (var att in attendances)
            {
                if (att.OvertimeHours.HasValue && att.OvertimeHours.Value > 0)
                {
                    totalOtHours += att.OvertimeHours.Value;
                }

                var regHours = att.RegularHours ?? (att.HoursWorked.HasValue ? Math.Min(8.0m, att.HoursWorked.Value) : 0m);

                switch (att.Status)
                {
                    case AttendanceStatus.Present:
                    case AttendanceStatus.WorkFromHome:
                        if (regHours > 0)
                        {
                            if (regHours >= 7.0m) actualWorkDays += 1.0m;
                            else if (regHours >= 3.5m) actualWorkDays += 0.5m;
                        }
                        else if (!att.RegularHours.HasValue && (!att.HoursWorked.HasValue || att.HoursWorked.Value == 0))
                        {
                            actualWorkDays += 1.0m;
                        }
                        break;

                    case AttendanceStatus.Late:
                    case AttendanceStatus.EarlyLeave:
                        if (regHours > 0)
                        {
                            if (regHours >= 6.5m) actualWorkDays += 1.0m;
                            else if (regHours >= 3.5m) actualWorkDays += 0.5m;
                        }
                        else if (!att.RegularHours.HasValue && (!att.HoursWorked.HasValue || att.HoursWorked.Value == 0))
                        {
                            actualWorkDays += 1.0m;
                        }
                        break;

                    default:
                        break;
                }
            }

            if (approvedOts != null)
            {
                var approvedList = approvedOts.Where(o => o.Status == OvertimeStatus.Approved).ToList();
                if (approvedList.Count > 0)
                {
                    totalOtHours = approvedList.Sum(o => o.RegisteredHours);
                }

                var paidList = approvedList.Where(o => o.CompensationType == OvertimeCompensationType.Paid).ToList();
                var paidOtAmount = includeOvertimePay
                    ? paidList.Sum(o => o.RegisteredHours * hourlyRate * (o.Multiplier > 0 ? o.Multiplier : 1.0m))
                    : 0m;

                // Phần tiền OT vượt trên mức 100% (1.0x) được miễn thuế TNCN theo quy định
                var nonTaxableOtAmount = includeOvertimePay
                    ? paidList.Sum(o => o.RegisteredHours * hourlyRate * Math.Max(0m, (o.Multiplier > 0 ? o.Multiplier : 1.0m) - 1.0m))
                    : 0m;

                return (actualWorkDays, totalOtHours, Math.Round(paidOtAmount, 0), Math.Round(nonTaxableOtAmount, 0));
            }

            var otPay = includeOvertimePay ? Math.Round(totalOtHours * hourlyRate * 1.0m, 0) : 0m;
            return (actualWorkDays, totalOtHours, otPay, 0m);
        }

        /// <summary>
        /// Tính tiền bảo hiểm bắt buộc người lao động phải nộp (10.5%).
        /// </summary>
        public static decimal CalculateInsurance(decimal baseSalary, bool includeInsurance = true)
        {
            if (!includeInsurance || baseSalary <= 0)
                return 0m;

            return Math.Round(baseSalary * TotalInsuranceRate, 0);
        }

        /// <summary>
        /// Tính thuế thu nhập cá nhân (PIT) theo biểu thuế lũy tiến từng phần 7 bậc của Việt Nam.
        /// </summary>
        public static (decimal TaxableIncome, decimal Tax) CalculatePersonalIncomeTax(
            decimal grossSalary,
            decimal insurance,
            decimal nonTaxableAllowance = 0m,
            decimal nonTaxableOtPay = 0m,
            decimal dependentCount = 0,
            bool includeTax = true)
        {
            if (!includeTax)
                return (0m, 0m);

            // Thu nhập chịu thuế = Tổng thu nhập Gross - Các khoản miễn thuế (Ăn trưa, phần OT vượt chuẩn)
            var incomeSubjectToTax = Math.Max(0m, grossSalary - nonTaxableAllowance - nonTaxableOtPay);

            // Các khoản giảm trừ: Giảm trừ gia cảnh bản thân (11tr) + người phụ thuộc (4.4tr/người) + Bảo hiểm bắt buộc
            var totalDeductions = PersonalRelief + (dependentCount * DependentRelief) + insurance;

            // Thu nhập tính thuế (TNTT)
            var assessableIncome = Math.Max(0m, incomeSubjectToTax - totalDeductions);

            if (assessableIncome <= 0)
                return (0m, 0m);

            decimal tax = 0m;

            // Biểu thuế lũy tiến từng phần (VNĐ/tháng):
            // Bậc 1: Đến 5 triệu: 5%
            // Bậc 2: Trên 5 tr đến 10 tr: 10% - 250,000
            // Bậc 3: Trên 10 tr đến 18 tr: 15% - 750,000
            // Bậc 4: Trên 18 tr đến 32 tr: 20% - 1,650,000
            // Bậc 5: Trên 32 tr đến 52 tr: 25% - 3,250,000
            // Bậc 6: Trên 52 tr đến 80 tr: 30% - 5,850,000
            // Bậc 7: Trên 80 triệu: 35% - 9,850,000
            if (assessableIncome <= 5000000m)
            {
                tax = assessableIncome * 0.05m;
            }
            else if (assessableIncome <= 10000000m)
            {
                tax = (assessableIncome * 0.10m) - 250000m;
            }
            else if (assessableIncome <= 18000000m)
            {
                tax = (assessableIncome * 0.15m) - 750000m;
            }
            else if (assessableIncome <= 32000000m)
            {
                tax = (assessableIncome * 0.20m) - 1650000m;
            }
            else if (assessableIncome <= 52000000m)
            {
                tax = (assessableIncome * 0.25m) - 3250000m;
            }
            else if (assessableIncome <= 80000000m)
            {
                tax = (assessableIncome * 0.30m) - 5850000m;
            }
            else
            {
                tax = (assessableIncome * 0.35m) - 9850000m;
            }

            return (assessableIncome, Math.Round(Math.Max(0m, tax), 0));
        }

        /// <summary>
        /// Tổng hợp toàn bộ bảng tính lương chuyên nghiệp cho một nhân viên.
        /// </summary>
        public static PayrollCalculationResult Calculate(
            decimal baseSalary,
            decimal allowance,
            int standardWorkingDays,
            decimal actualWorkDays,
            decimal paidLeaveDays,
            decimal overtimeHours,
            decimal overtimePay,
            decimal totalBonus,
            decimal totalPenalty,
            bool calculateAttendance = true,
            bool includeInsurance = true,
            bool includeTax = true,
            decimal? nonTaxableOtPay = null)
        {
            var totalPaidDays = actualWorkDays + paidLeaveDays;

            decimal actualBasicSalary;
            if (calculateAttendance && standardWorkingDays > 0)
            {
                var ratio = Math.Min(1.0m, totalPaidDays / (decimal)standardWorkingDays);
                actualBasicSalary = Math.Round(baseSalary * ratio, 0);
            }
            else
            {
                actualBasicSalary = baseSalary;
            }

            // Tổng thu nhập dự kiến trước thuế (Gross) = Lương cơ bản theo công + Phụ cấp + Thưởng + Tiền làm thêm giờ
            var grossSalary = actualBasicSalary + allowance + totalBonus + overtimePay;

            // Bảo hiểm 10.5% trên lương cơ bản
            var insurance = CalculateInsurance(baseSalary, includeInsurance);

            // Thuế TNCN
            // Phụ cấp ăn trưa miễn thuế tối đa 730,000 VND nếu có phụ cấp
            var nonTaxableAllowance = Math.Min(allowance, 730000m);
            // Phần chênh lệch OT vượt 100% được miễn thuế theo Luật Thuế TNCN
            var nonTaxableOt = nonTaxableOtPay ?? (overtimeHours > 0 ? Math.Round(overtimePay / 3.0m, 0) : 0m);

            var (taxableIncome, tax) = CalculatePersonalIncomeTax(
                grossSalary,
                insurance,
                nonTaxableAllowance,
                nonTaxableOt,
                dependentCount: 0,
                includeTax: includeTax);

            // Lương thực nhận (Net) = Gross - Phạt - Bảo hiểm - Thuế
            var netSalary = Math.Max(0m, grossSalary - totalPenalty - insurance - tax);

            return new PayrollCalculationResult
            {
                BaseSalary = baseSalary,
                StandardWorkingDays = standardWorkingDays,
                ActualWorkDays = actualWorkDays,
                PaidLeaveDays = paidLeaveDays,
                TotalPaidDays = totalPaidDays,
                ActualBasicSalary = actualBasicSalary,
                Allowance = allowance,
                OvertimeHours = overtimeHours,
                OvertimePay = overtimePay,
                TotalBonus = totalBonus,
                TotalPenalty = totalPenalty,
                GrossSalary = grossSalary,
                Insurance = insurance,
                TaxableIncome = taxableIncome,
                PersonalIncomeTax = tax,
                NetSalary = netSalary
            };
        }
    }
}
