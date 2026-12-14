using ClosedXML.Excel;
using QLNS.Core.Dto;
using QLNSCore.Entities;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;

namespace QLNS.API.Helpers
{
    public static partial class EmployeeExcelHelper
    {
        private static readonly Regex EmailRegex = new(@"^[^\s@]+@[^\s@]+\.[^\s@]+$", RegexOptions.Compiled);
        private static readonly Regex PhoneDigitsRegex = new(@"^\d{9,15}$", RegexOptions.Compiled);

        public static (List<AddEmployeeDto> ValidRows, List<string> Errors) ParseAndValidateExcel(
            Stream stream,
            IEnumerable<DepartmentDto> departments,
            IEnumerable<PositionDto> positions,
            IEnumerable<WorkShiftDto> shifts)
        {
            using var wb = new XLWorkbook(stream);
            var ws = wb.Worksheets.FirstOrDefault(w =>
                string.Equals(w.Name, "Employees", StringComparison.OrdinalIgnoreCase))
                ?? wb.Worksheets.FirstOrDefault();

            if (ws == null)
                throw new InvalidOperationException("File Excel không chứa sheet dữ liệu hợp lệ.");

            // Kiểm tra nghiêm ngặt dòng tiêu đề (Row 2) phải khớp 100% biểu mẫu 23 cột
            for (int i = 0; i < TemplateHeaders.Length; i++)
            {
                var actual = ws.Cell(HeaderRow, i + 1).GetString().Trim();
                if (!string.Equals(actual, TemplateHeaders[i], StringComparison.OrdinalIgnoreCase))
                {
                    throw new InvalidOperationException(
                        $"File Excel không đúng định dạng biểu mẫu tại cột {i + 1} (yêu cầu '{TemplateHeaders[i]}', nhận được '{actual}'). Vui lòng tải file mẫu Excel mới nhất.");
                }
            }

            var deptList = departments.ToList();
            var posList = positions.ToList();
            var shiftList = shifts.ToList();
            var defaultShift = shiftList.FirstOrDefault(s => s.IsDefault) ?? shiftList.FirstOrDefault();
            var today = DateOnly.FromDateTime(DateTime.Today);

            var validRows = new List<AddEmployeeDto>();
            var errors = new List<string>();
            var lastRow = ws.LastRowUsed()?.RowNumber() ?? HeaderRow;

            for (int r = DataStartRow; r <= lastRow; r++)
            {
                var fullName = ws.Cell(r, 1).GetString().Trim();
                var email = ws.Cell(r, 2).GetString().Trim();
                var phone = ws.Cell(r, 3).GetString().Trim();

                if (string.IsNullOrWhiteSpace(fullName) && string.IsNullOrWhiteSpace(email) && string.IsNullOrWhiteSpace(phone))
                    continue;

                // Bỏ qua dòng dữ liệu mẫu nếu người dùng không xóa
                if (string.Equals(email, "mau.nv@gmail.com", StringComparison.OrdinalIgnoreCase)
                    && string.Equals(fullName, "Nguyễn Văn Mẫu", StringComparison.OrdinalIgnoreCase))
                    continue;

                var rowErrors = new List<string>();

                if (fullName.Length < 2)
                    rowErrors.Add("Họ và tên phải có ít nhất 2 ký tự");

                if (string.IsNullOrWhiteSpace(email) || !EmailRegex.IsMatch(email))
                    rowErrors.Add("Email không đúng định dạng");

                var phoneDigits = Regex.Replace(phone, @"[\s\-().+]", string.Empty);
                if (string.IsNullOrWhiteSpace(phone) || !PhoneDigitsRegex.IsMatch(phoneDigits))
                    rowErrors.Add("Số điện thoại không hợp lệ (9-15 chữ số)");

                var dob = ParseDateCell(ws.Cell(r, 4));
                if (!dob.HasValue)
                    rowErrors.Add("Ngày sinh không hợp lệ (yyyy-MM-dd hoặc dd/MM/yyyy)");
                else if (dob.Value > today)
                    rowErrors.Add("Ngày sinh không được lớn hơn ngày hiện tại");

                var genderRaw = ws.Cell(r, 5).GetString().Trim();
                var gender = ParseGender(genderRaw, out var genderOk);
                if (!genderOk)
                    rowErrors.Add($"Giới tính '{genderRaw}' không hợp lệ (Nam / Nữ / Khác)");

                var statusRaw = ws.Cell(r, 6).GetString().Trim();
                var status = ParseStatus(statusRaw, out var statusOk);
                if (!statusOk)
                    rowErrors.Add($"Trạng thái '{statusRaw}' không hợp lệ (Đang làm việc / Thử việc / Tạm nghỉ / Đã nghỉ việc)");

                var deptName = ws.Cell(r, 7).GetString().Trim();
                var dept = deptList.FirstOrDefault(d =>
                    string.Equals(d.DepartmentName, deptName, StringComparison.OrdinalIgnoreCase)
                    || string.Equals(d.Code, deptName, StringComparison.OrdinalIgnoreCase));
                if (dept == null)
                    rowErrors.Add($"Không tìm thấy phòng ban '{deptName}'");

                var posName = ws.Cell(r, 8).GetString().Trim();
                var pos = posList.FirstOrDefault(p =>
                    string.Equals(p.PositionName, posName, StringComparison.OrdinalIgnoreCase));
                if (pos == null)
                    rowErrors.Add($"Không tìm thấy chức vụ '{posName}'");

                var shiftName = ws.Cell(r, 9).GetString().Trim();
                var shift = FindShift(shiftList, shiftName, defaultShift);
                if (shiftList.Count > 0 && string.IsNullOrWhiteSpace(shiftName))
                    rowErrors.Add("Chưa chọn ca làm việc");
                else if (!string.IsNullOrWhiteSpace(shiftName) && shift == null)
                    rowErrors.Add($"Không tìm thấy ca làm việc '{shiftName}'");

                var joinDate = ParseDateCell(ws.Cell(r, 10));
                if (!joinDate.HasValue)
                    rowErrors.Add("Ngày gia nhập không hợp lệ (yyyy-MM-dd hoặc dd/MM/yyyy)");

                DateOnly? citizenIssueDate = null;
                if (!ws.Cell(r, 13).IsEmpty())
                {
                    citizenIssueDate = ParseDateCell(ws.Cell(r, 13));
                    if (!citizenIssueDate.HasValue)
                        rowErrors.Add("Ngày cấp CCCD không hợp lệ");
                }

                int dependents = 0;
                var depRaw = ws.Cell(r, 17).GetString().Trim();
                if (!string.IsNullOrWhiteSpace(depRaw) && (!int.TryParse(depRaw, out dependents) || dependents < 0))
                    rowErrors.Add("Số người phụ thuộc phải là số nguyên >= 0");

                if (rowErrors.Count > 0)
                {
                    var label = string.IsNullOrWhiteSpace(fullName) ? $"Dòng {r}" : $"Dòng {r} ({fullName})";
                    errors.Add($"{label}: {string.Join("; ", rowErrors)}.");
                    continue;
                }

                validRows.Add(new AddEmployeeDto
                {
                    FullName = fullName,
                    Email = email,
                    PhoneNumber = phone,
                    DateOfBirth = dob!.Value,
                    Gender = gender,
                    Status = status,
                    DepartmentId = dept!.Id,
                    PositionId = pos!.Id,
                    WorkShiftId = shift?.Id,
                    JoinDate = joinDate!.Value,
                    Address = ws.Cell(r, 11).GetString().Trim(),
                    CitizenId = NullIfEmpty(ws.Cell(r, 12).GetString()),
                    CitizenIdIssueDate = citizenIssueDate,
                    CitizenIdIssuePlace = NullIfEmpty(ws.Cell(r, 14).GetString()),
                    TaxCode = NullIfEmpty(ws.Cell(r, 15).GetString()),
                    SocialInsuranceNumber = NullIfEmpty(ws.Cell(r, 16).GetString()),
                    DependentsCount = dependents,
                    BankAccountNumber = NullIfEmpty(ws.Cell(r, 18).GetString()),
                    BankName = NullIfEmpty(ws.Cell(r, 19).GetString()),
                    BankBranch = NullIfEmpty(ws.Cell(r, 20).GetString()),
                    EmergencyContactName = NullIfEmpty(ws.Cell(r, 21).GetString()),
                    EmergencyContactPhone = NullIfEmpty(ws.Cell(r, 22).GetString()),
                    EmergencyContactRelationship = NullIfEmpty(ws.Cell(r, 23).GetString())
                });
            }

            return (validRows, errors);
        }

        private static WorkShiftDto? FindShift(List<WorkShiftDto> shifts, string raw, WorkShiftDto? defaultShift)
        {
            if (string.IsNullOrWhiteSpace(raw)) return defaultShift;
            return shifts.FirstOrDefault(s =>
            {
                var label = $"{s.Name} ({s.StartTime:hh\\:mm} - {s.EndTime:hh\\:mm})";
                return string.Equals(s.Name, raw, StringComparison.OrdinalIgnoreCase)
                    || string.Equals(label, raw, StringComparison.OrdinalIgnoreCase);
            });
        }

        private static string? NullIfEmpty(string? val) =>
            string.IsNullOrWhiteSpace(val) ? null : val.Trim();

        private static DateOnly? ParseDateCell(IXLCell cell)
        {
            if (cell.IsEmpty()) return null;
            if (cell.DataType == XLDataType.DateTime)
                return DateOnly.FromDateTime(cell.GetDateTime());

            var raw = cell.GetString().Trim();
            if (DateOnly.TryParseExact(raw, new[] { "yyyy-MM-dd", "dd/MM/yyyy", "d/M/yyyy", "MM/dd/yyyy" }, CultureInfo.InvariantCulture, DateTimeStyles.None, out var parsed))
                return parsed;
            if (DateTime.TryParse(raw, CultureInfo.InvariantCulture, DateTimeStyles.None, out var dt))
                return DateOnly.FromDateTime(dt);
            return null;
        }

        private static Gender ParseGender(string raw, out bool valid)
        {
            valid = true;
            var s = (raw ?? string.Empty).Trim().ToLowerInvariant();
            if (string.IsNullOrEmpty(s) || s is "male" or "nam" or "1") return Gender.Male;
            if (s is "female" or "nữ" or "nu" or "2") return Gender.Female;
            if (s is "other" or "khác" or "khac" or "3") return Gender.Other;
            valid = false;
            return Gender.Male;
        }

        private static EmployeeStatus ParseStatus(string raw, out bool valid)
        {
            valid = true;
            var s = (raw ?? string.Empty).Trim().ToLowerInvariant();
            if (string.IsNullOrEmpty(s) || s is "active" or "đang làm việc" or "dang lam viec" or "1") return EmployeeStatus.Active;
            if (s is "probation" or "thử việc" or "thu viec" or "4") return EmployeeStatus.Probation;
            if (s is "inactive" or "tạm nghỉ" or "tam nghi" or "2") return EmployeeStatus.Inactive;
            if (s is "resigned" or "đã nghỉ" or "đã nghỉ việc" or "da nghi" or "da nghi viec" or "3") return EmployeeStatus.Resigned;
            valid = false;
            return EmployeeStatus.Active;
        }
    }
}
