using ClosedXML.Excel;
using QLNS.Core.Dto;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace QLNS.API.Helpers
{
    public static class DepartmentExcelHelper
    {
        private const int HeaderRow = 1;
        private const int DataStartRow = 2;
        private const int MaxValidationRow = 500;

        public static readonly string[] TemplateHeaders =
        {
            "Tên phòng ban *",
            "Trưởng phòng ban (Email / Mã NV) *",
            "Mô tả chức năng"
        };

        public static byte[] BuildTemplateBytes(IEnumerable<EmployeeDto> employees)
        {
            var empList = employees.ToList();
            using var wb = new XLWorkbook();
            var ws = wb.Worksheets.Add("Departments");
            var refWs = wb.Worksheets.Add("Reference");

            for (int i = 0; i < TemplateHeaders.Length; i++)
            {
                var cell = ws.Cell(HeaderRow, i + 1);
                cell.Value = TemplateHeaders[i];
                cell.Style.Font.Bold = true;
                cell.Style.Font.FontColor = XLColor.White;
                cell.Style.Fill.BackgroundColor = XLColor.FromHtml("#4338CA");
                cell.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
                cell.Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;
            }
            ws.Row(HeaderRow).Height = 24;

            var sampleManager = empList.FirstOrDefault()?.Email ?? "admin@gmail.com";
            string[] samples =
            {
                "Phòng Dự Án Mẫu",
                sampleManager,
                "Quản lý và điều phối các dự án phần mềm (dòng mẫu)"
            };

            for (int i = 0; i < samples.Length; i++)
            {
                var cell = ws.Cell(DataStartRow, i + 1);
                cell.Value = samples[i];
                cell.Style.Font.Italic = true;
                cell.Style.Font.FontColor = XLColor.FromHtml("#475569");
                cell.Style.Fill.BackgroundColor = XLColor.FromHtml("#FEFCE8");
            }

            // Reference sheet
            refWs.Cell(1, 1).Value = "Email nhân viên (dùng cho cột Trưởng phòng ban)";
            refWs.Cell(1, 2).Value = "Mã NV";
            refWs.Cell(1, 3).Value = "Họ và tên";
            refWs.Cell(1, 4).Value = "Ghi chú hướng dẫn";
            refWs.Range(1, 1, 1, 4).Style.Font.Bold = true;
            refWs.Range(1, 1, 1, 4).Style.Fill.BackgroundColor = XLColor.FromHtml("#E2E8F0");

            for (int i = 0; i < empList.Count; i++)
            {
                refWs.Cell(i + 2, 1).Value = empList[i].Email;
                refWs.Cell(i + 2, 2).Value = empList[i].Code;
                refWs.Cell(i + 2, 3).Value = empList[i].FullName;
            }

            string[] notes =
            {
                "Các cột có dấu (*) là bắt buộc phải nhập.",
                "Dòng 2 (Phòng Dự Án Mẫu) là dòng ví dụ mẫu, hệ thống sẽ tự động bỏ qua nếu giữ nguyên.",
                "Cột Trưởng phòng ban chấp nhận Email, Mã NV hoặc Họ tên chính xác của nhân viên hiện có.",
                "Không thay đổi tên hoặc thứ tự các cột tiêu đề ở dòng 1 của sheet Departments."
            };
            for (int i = 0; i < notes.Length; i++) refWs.Cell(i + 2, 4).Value = notes[i];

            if (empList.Count > 0)
            {
                var listRange = $"='{refWs.Name}'!$A$2:$A${empList.Count + 1}";
                var validation = ws.Range(DataStartRow, 2, MaxValidationRow, 2).CreateDataValidation();
                validation.List(listRange, true);
                validation.IgnoreBlanks = true;
                validation.InCellDropdown = true;
            }

            ws.SheetView.FreezeRows(HeaderRow);
            ws.Columns().AdjustToContents();
            refWs.Columns().AdjustToContents();

            using var ms = new MemoryStream();
            wb.SaveAs(ms);
            return ms.ToArray();
        }

        public static (List<AddDepartmentDto> ValidRows, List<string> Errors) ParseAndValidateExcel(
            Stream stream,
            IEnumerable<EmployeeDto> employees,
            IEnumerable<DepartmentDto>? existingDepartments = null)
        {
            using var wb = new XLWorkbook(stream);
            var ws = wb.Worksheets.FirstOrDefault(w =>
                string.Equals(w.Name, "Departments", StringComparison.OrdinalIgnoreCase))
                ?? wb.Worksheets.FirstOrDefault();

            if (ws == null)
                throw new InvalidOperationException("File Excel không chứa sheet dữ liệu hợp lệ.");

            for (int i = 0; i < TemplateHeaders.Length; i++)
            {
                var actual = ws.Cell(HeaderRow, i + 1).GetString().Trim();
                if (!string.Equals(actual, TemplateHeaders[i], StringComparison.OrdinalIgnoreCase))
                {
                    var colLetter = XLHelper.GetColumnLetterFromNumber(i + 1);
                    throw new InvalidOperationException(
                        $"File Excel không đúng định dạng biểu mẫu tại ô {colLetter}{HeaderRow} (yêu cầu '{TemplateHeaders[i]}', nhận được '{actual}'). Vui lòng tải file mẫu Excel chuẩn.");
                }
            }

            var empList = employees.ToList();
            var existingNames = (existingDepartments ?? Enumerable.Empty<DepartmentDto>())
                .Select(d => d.DepartmentName.Trim().ToLowerInvariant())
                .ToHashSet();
            var seenNamesInFile = new HashSet<string>();

            var validRows = new List<AddDepartmentDto>();
            var errors = new List<string>();
            var lastRow = ws.LastRowUsed()?.RowNumber() ?? HeaderRow;

            for (int r = DataStartRow; r <= lastRow; r++)
            {
                var deptName = ws.Cell(r, 1).GetString().Trim();
                var managerRaw = ws.Cell(r, 2).GetString().Trim();
                var description = ws.Cell(r, 3).GetString().Trim();

                if (string.IsNullOrWhiteSpace(deptName) && string.IsNullOrWhiteSpace(managerRaw) && string.IsNullOrWhiteSpace(description))
                    continue;

                if (string.Equals(deptName, "Phòng Dự Án Mẫu", StringComparison.OrdinalIgnoreCase))
                    continue;

                var rowErrors = new List<string>();
                if (deptName.Length < 2)
                {
                    rowErrors.Add($"Ô A{r}: Tên phòng ban không hợp lệ (cần tối thiểu 2 ký tự)");
                }
                else
                {
                    var normName = deptName.ToLowerInvariant();
                    if (existingNames.Contains(normName))
                        rowErrors.Add($"Ô A{r}: Phòng ban '{deptName}' đã tồn tại trong hệ thống");
                    else if (!seenNamesInFile.Add(normName))
                        rowErrors.Add($"Ô A{r}: Tên phòng ban '{deptName}' bị trùng lặp trong file Excel");
                }

                Guid? managerId = null;
                if (string.IsNullOrWhiteSpace(managerRaw))
                {
                    if (empList.Count > 0)
                        rowErrors.Add($"Ô B{r}: Không hợp lệ — chưa nhập Trưởng phòng ban");
                }
                else
                {
                    var emp = empList.FirstOrDefault(e =>
                        string.Equals(e.Email, managerRaw, StringComparison.OrdinalIgnoreCase)
                        || string.Equals(e.Code, managerRaw, StringComparison.OrdinalIgnoreCase)
                        || string.Equals(e.FullName, managerRaw, StringComparison.OrdinalIgnoreCase));
                    if (emp == null)
                        rowErrors.Add($"Ô B{r}: Trưởng phòng ban '{managerRaw}' không phải là nhân viên hiện có trong hệ thống");
                    else
                        managerId = emp.Id;
                }

                if (rowErrors.Count > 0)
                {
                    errors.Add($"Dòng {r}: {string.Join("; ", rowErrors)}.");
                    continue;
                }

                validRows.Add(new AddDepartmentDto
                {
                    DepartmentName = deptName,
                    ManagerEmployeeId = managerId,
                    Description = description
                });
            }

            return (validRows, errors);
        }
    }
}
