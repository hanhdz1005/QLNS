using ClosedXML.Excel;
using QLNS.Core.Dto;
using QLNSCore.Entities;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;

namespace QLNS.API.Helpers
{
    public static class ContractExcelHelper
    {
        private const int HeaderRow = 1;
        private const int DataStartRow = 2;
        private const int MaxValidationRow = 500;

        // 10 cột khớp 100% với ContractFormModal.vue
        public static readonly string[] TemplateHeaders =
        {
            "Nhân viên (Email / Mã NV) *",
            "Số hợp đồng *",
            "Loại hợp đồng *",
            "Trạng thái",
            "Ngày bắt đầu * (yyyy-MM-dd)",
            "Ngày kết thúc (yyyy-MM-dd)",
            "Ngày ký * (yyyy-MM-dd)",
            "Lương hợp đồng (VNĐ) *",
            "Lương đóng BHXH (VNĐ) *",
            "Ghi chú"
        };

        public static byte[] BuildTemplateBytes(IEnumerable<EmployeeDto> employees)
        {
            var empList = employees.ToList();
            using var wb = new XLWorkbook();
            var ws = wb.Worksheets.Add("Contracts");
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

            ws.Range(DataStartRow, 2, MaxValidationRow, 2).Style.NumberFormat.Format = "@";
            foreach (var col in new[] { 5, 6, 7 })
                ws.Range(DataStartRow, col, MaxValidationRow, col).Style.NumberFormat.Format = "yyyy-MM-dd";
            foreach (var col in new[] { 8, 9 })
                ws.Range(DataStartRow, col, MaxValidationRow, col).Style.NumberFormat.Format = "#,##0";

            var sampleEmp = empList.FirstOrDefault()?.Email ?? "admin@gmail.com";
            var today = DateTime.Today;
            object[] samples =
            {
                sampleEmp,
                "HD-MAU-2026-001",
                "Xác định thời hạn",
                "Đang hiệu lực",
                today.ToString("yyyy-MM-dd"),
                today.AddYears(1).ToString("yyyy-MM-dd"),
                today.ToString("yyyy-MM-dd"),
                15000000,
                5000000,
                "Hợp đồng mẫu (hệ thống tự bỏ qua dòng này)"
            };

            for (int i = 0; i < samples.Length; i++)
            {
                var cell = ws.Cell(DataStartRow, i + 1);
                cell.Value = XLCellValue.FromObject(samples[i]);
                cell.Style.Font.Italic = true;
                cell.Style.Font.FontColor = XLColor.FromHtml("#475569");
                cell.Style.Fill.BackgroundColor = XLColor.FromHtml("#FEFCE8");
            }

            BuildReferenceSheet(refWs, empList);

            if (empList.Count > 0) ApplyDropdown(ws, 1, refWs, 1, 2, empList.Count + 1);
            ApplyDropdown(ws, 3, refWs, 4, 2, 6); // Loại hợp đồng
            ApplyDropdown(ws, 4, refWs, 5, 2, 4); // Trạng thái

            ws.SheetView.FreezeRows(HeaderRow);
            ws.Columns().AdjustToContents();
            refWs.Columns().AdjustToContents();

            using var ms = new MemoryStream();
            wb.SaveAs(ms);
            return ms.ToArray();
        }

        private static void BuildReferenceSheet(IXLWorksheet refWs, List<EmployeeDto> empList)
        {
            string[] refHeaders =
            {
                "Email nhân viên",
                "Mã NV",
                "Họ và tên",
                "Loại hợp đồng",
                "Trạng thái",
                "Ghi chú hướng dẫn"
            };
            for (int i = 0; i < refHeaders.Length; i++)
            {
                var c = refWs.Cell(1, i + 1);
                c.Value = refHeaders[i];
                c.Style.Font.Bold = true;
                c.Style.Fill.BackgroundColor = XLColor.FromHtml("#E2E8F0");
            }

            for (int i = 0; i < empList.Count; i++)
            {
                refWs.Cell(i + 2, 1).Value = empList[i].Email;
                refWs.Cell(i + 2, 2).Value = empList[i].Code;
                refWs.Cell(i + 2, 3).Value = empList[i].FullName;
            }

            string[] types = { "Thử việc", "Xác định thời hạn", "Không xác định thời hạn", "Thực tập", "Bán thời gian" };
            for (int i = 0; i < types.Length; i++) refWs.Cell(i + 2, 4).Value = types[i];

            string[] statuses = { "Đang hiệu lực", "Hết hạn", "Đã chấm dứt" };
            for (int i = 0; i < statuses.Length; i++) refWs.Cell(i + 2, 5).Value = statuses[i];

            string[] notes =
            {
                "Các cột có dấu (*) là bắt buộc phải nhập.",
                "Dòng 2 (HD-MAU-2026-001) là dòng ví dụ mẫu, hệ thống sẽ tự động bỏ qua nếu giữ nguyên.",
                "Cột Nhân viên chấp nhận Email, Mã NV hoặc Họ tên chính xác của nhân viên hiện có.",
                "Định dạng ngày hỗ trợ: yyyy-MM-dd hoặc dd/MM/yyyy. Cột Ngày kết thúc có thể để trống với HĐ không xác định thời hạn.",
                "Không thay đổi tên hoặc thứ tự các cột tiêu đề ở dòng 1 của sheet Contracts."
            };
            for (int i = 0; i < notes.Length; i++) refWs.Cell(i + 2, 6).Value = notes[i];
        }

        private static void ApplyDropdown(IXLWorksheet ws, int targetCol, IXLWorksheet refWs, int refCol, int startRow, int endRow)
        {
            var colLetter = XLHelper.GetColumnLetterFromNumber(refCol);
            var listRange = $"='{refWs.Name}'!${colLetter}${startRow}:${colLetter}${endRow}";
            var validation = ws.Range(DataStartRow, targetCol, MaxValidationRow, targetCol).CreateDataValidation();
            validation.List(listRange, true);
            validation.IgnoreBlanks = true;
            validation.InCellDropdown = true;
        }

        public static (List<AddContractDto> ValidRows, List<string> Errors) ParseAndValidateExcel(
            Stream stream,
            IEnumerable<EmployeeDto> employees,
            IEnumerable<ContractDto>? existingContracts = null)
        {
            using var wb = new XLWorkbook(stream);
            var ws = wb.Worksheets.FirstOrDefault(w =>
                string.Equals(w.Name, "Contracts", StringComparison.OrdinalIgnoreCase))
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
            var existingNumbers = (existingContracts ?? Enumerable.Empty<ContractDto>())
                .Select(c => c.ContractNumber.Trim().ToLowerInvariant())
                .ToHashSet();
            var seenNumbersInFile = new HashSet<string>();

            var validRows = new List<AddContractDto>();
            var errors = new List<string>();
            var lastRow = ws.LastRowUsed()?.RowNumber() ?? HeaderRow;

            for (int r = DataStartRow; r <= lastRow; r++)
            {
                var empRaw = ws.Cell(r, 1).GetString().Trim();
                var contractNum = ws.Cell(r, 2).GetString().Trim();

                if (string.IsNullOrWhiteSpace(empRaw) && string.IsNullOrWhiteSpace(contractNum))
                    continue;

                if (string.Equals(contractNum, "HD-MAU-2026-001", StringComparison.OrdinalIgnoreCase))
                    continue;

                var rowErrors = new List<string>();

                EmployeeDto? emp = null;
                if (string.IsNullOrWhiteSpace(empRaw))
                {
                    rowErrors.Add($"Ô A{r}: Không hợp lệ — chưa nhập thông tin nhân viên");
                }
                else
                {
                    emp = empList.FirstOrDefault(e =>
                        string.Equals(e.Email, empRaw, StringComparison.OrdinalIgnoreCase)
                        || string.Equals(e.Code, empRaw, StringComparison.OrdinalIgnoreCase)
                        || string.Equals(e.FullName, empRaw, StringComparison.OrdinalIgnoreCase));
                    if (emp == null)
                        rowErrors.Add($"Ô A{r}: Nhân viên '{empRaw}' không tồn tại trong hệ thống");
                }

                if (string.IsNullOrWhiteSpace(contractNum))
                {
                    rowErrors.Add($"Ô B{r}: Không hợp lệ — chưa nhập số hợp đồng");
                }
                else
                {
                    var normNum = contractNum.ToLowerInvariant();
                    if (existingNumbers.Contains(normNum))
                        rowErrors.Add($"Ô B{r}: Số hợp đồng '{contractNum}' đã tồn tại trong hệ thống");
                    else if (!seenNumbersInFile.Add(normNum))
                        rowErrors.Add($"Ô B{r}: Số hợp đồng '{contractNum}' bị trùng lặp trong file Excel");
                }

                var typeRaw = ws.Cell(r, 3).GetString().Trim();
                var contractType = ParseContractType(typeRaw, out var typeOk);
                if (!typeOk)
                    rowErrors.Add($"Ô C{r}: Loại hợp đồng '{typeRaw}' không hợp lệ");

                var statusRaw = ws.Cell(r, 4).GetString().Trim();
                var status = ParseContractStatus(statusRaw, out var statusOk);
                if (!statusOk)
                    rowErrors.Add($"Ô D{r}: Trạng thái '{statusRaw}' không hợp lệ");

                var startDate = ParseDateCell(ws.Cell(r, 5));
                if (!startDate.HasValue)
                    rowErrors.Add($"Ô E{r}: Ngày bắt đầu không hợp lệ");

                DateOnly? endDate = null;
                if (!ws.Cell(r, 6).IsEmpty())
                {
                    endDate = ParseDateCell(ws.Cell(r, 6));
                    if (!endDate.HasValue)
                        rowErrors.Add($"Ô F{r}: Ngày kết thúc không hợp lệ");
                    else if (startDate.HasValue && endDate.Value < startDate.Value)
                        rowErrors.Add($"Ô F{r}: Ngày kết thúc phải lớn hơn hoặc bằng ngày bắt đầu (ô E{r})");
                }

                var signDate = ParseDateCell(ws.Cell(r, 7));
                if (!signDate.HasValue)
                    rowErrors.Add($"Ô G{r}: Ngày ký hợp đồng không hợp lệ");

                if (!TryParseDecimalCell(ws.Cell(r, 8), out var contractSalary) || contractSalary <= 0)
                    rowErrors.Add($"Ô H{r}: Lương hợp đồng không hợp lệ (phải lớn hơn 0)");

                if (!TryParseDecimalCell(ws.Cell(r, 9), out var insuranceSalary) || insuranceSalary < 0)
                    rowErrors.Add($"Ô I{r}: Lương đóng BHXH không hợp lệ (không được nhỏ hơn 0)");

                if (rowErrors.Count > 0)
                {
                    errors.Add($"Dòng {r}: {string.Join("; ", rowErrors)}.");
                    continue;
                }

                validRows.Add(new AddContractDto
                {
                    EmployeeId = emp!.Id,
                    ContractNumber = contractNum,
                    ContractType = contractType,
                    Status = status,
                    StartDate = startDate!.Value,
                    EndDate = endDate,
                    SignDate = signDate!.Value,
                    ContractSalary = contractSalary,
                    InsuranceSalary = insuranceSalary,
                    Notes = string.IsNullOrWhiteSpace(ws.Cell(r, 10).GetString()) ? null : ws.Cell(r, 10).GetString().Trim()
                });
            }

            return (validRows, errors);
        }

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

        private static bool TryParseDecimalCell(IXLCell cell, out decimal value)
        {
            value = 0m;
            if (cell.IsEmpty()) return false;
            if (cell.DataType == XLDataType.Number)
            {
                value = Convert.ToDecimal(cell.GetDouble());
                return true;
            }
            var cleaned = cell.GetString().Trim().Replace(",", string.Empty).Replace(" ", string.Empty);
            return decimal.TryParse(cleaned, NumberStyles.Any, CultureInfo.InvariantCulture, out value);
        }

        private static ContractType ParseContractType(string raw, out bool valid)
        {
            valid = true;
            var s = (raw ?? string.Empty).Trim().ToLowerInvariant();
            if (s is "thử việc" or "thu viec" or "probation" or "1") return ContractType.Probation;
            if (s is "xác định thời hạn" or "xac dinh thoi han" or "definiteterm" or "definite term" or "2") return ContractType.DefiniteTerm;
            if (s is "không xác định thời hạn" or "khong xac dinh thoi han" or "indefiniteterm" or "indefinite term" or "3") return ContractType.IndefiniteTerm;
            if (s is "thực tập" or "thuc tap" or "internship" or "4") return ContractType.Internship;
            if (s is "bán thời gian" or "ban thoi gian" or "parttime" or "part time" or "5") return ContractType.PartTime;
            valid = false;
            return ContractType.DefiniteTerm;
        }

        private static ContractStatus ParseContractStatus(string raw, out bool valid)
        {
            valid = true;
            var s = (raw ?? string.Empty).Trim().ToLowerInvariant();
            if (string.IsNullOrEmpty(s) || s is "đang hiệu lực" or "dang hieu luc" or "active" or "1") return ContractStatus.Active;
            if (s is "hết hạn" or "het han" or "expired" or "2") return ContractStatus.Expired;
            if (s is "đã chấm dứt" or "da cham dut" or "terminated" or "3") return ContractStatus.Terminated;
            valid = false;
            return ContractStatus.Active;
        }
    }
}
