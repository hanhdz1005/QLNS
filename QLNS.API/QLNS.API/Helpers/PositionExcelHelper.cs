using ClosedXML.Excel;
using QLNS.Core.Dto;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;

namespace QLNS.API.Helpers
{
    public static class PositionExcelHelper
    {
        private const int HeaderRow = 1;
        private const int DataStartRow = 2;

        public static readonly string[] TemplateHeaders =
        {
            "Tên chức vụ *",
            "Mức lương chuẩn (VNĐ) *",
            "Mô tả công việc"
        };

        public static byte[] BuildTemplateBytes(IEnumerable<PositionDto> existingPositions)
        {
            var posList = existingPositions.ToList();
            using var wb = new XLWorkbook();
            var ws = wb.Worksheets.Add("Positions");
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

            ws.Range(DataStartRow, 2, 500, 2).Style.NumberFormat.Format = "#,##0";

            ws.Cell(DataStartRow, 1).Value = "Chức vụ mẫu";
            ws.Cell(DataStartRow, 2).Value = 15000000;
            ws.Cell(DataStartRow, 3).Value = "Mô tả trách nhiệm công việc mẫu (hệ thống tự bỏ qua dòng này)";
            var sampleRange = ws.Range(DataStartRow, 1, DataStartRow, 3);
            sampleRange.Style.Font.Italic = true;
            sampleRange.Style.Font.FontColor = XLColor.FromHtml("#475569");
            sampleRange.Style.Fill.BackgroundColor = XLColor.FromHtml("#FEFCE8");

            // Reference sheet
            refWs.Cell(1, 1).Value = "Chức vụ đã có trong hệ thống";
            refWs.Cell(1, 2).Value = "Ghi chú hướng dẫn";
            refWs.Range(1, 1, 1, 2).Style.Font.Bold = true;
            refWs.Range(1, 1, 1, 2).Style.Fill.BackgroundColor = XLColor.FromHtml("#E2E8F0");

            for (int i = 0; i < posList.Count; i++)
                refWs.Cell(i + 2, 1).Value = posList[i].PositionName;

            string[] notes =
            {
                "Các cột có dấu (*) là bắt buộc phải nhập.",
                "Mức lương chuẩn (VNĐ) phải là số lớn hơn 0.",
                "Dòng 2 (Chức vụ mẫu) là dòng ví dụ mẫu, hệ thống sẽ tự động bỏ qua nếu giữ nguyên.",
                "Không thay đổi tên hoặc thứ tự các cột tiêu đề ở dòng 1 của sheet Positions."
            };
            for (int i = 0; i < notes.Length; i++) refWs.Cell(i + 2, 2).Value = notes[i];

            ws.SheetView.FreezeRows(HeaderRow);
            ws.Columns().AdjustToContents();
            refWs.Columns().AdjustToContents();

            using var ms = new MemoryStream();
            wb.SaveAs(ms);
            return ms.ToArray();
        }

        public static (List<AddPositionDto> ValidRows, List<string> Errors) ParseAndValidateExcel(
            Stream stream,
            IEnumerable<PositionDto>? existingPositions = null)
        {
            using var wb = new XLWorkbook(stream);
            var ws = wb.Worksheets.FirstOrDefault(w =>
                string.Equals(w.Name, "Positions", StringComparison.OrdinalIgnoreCase))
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

            var existingNames = (existingPositions ?? Enumerable.Empty<PositionDto>())
                .Select(p => p.PositionName.Trim().ToLowerInvariant())
                .ToHashSet();
            var seenInFile = new HashSet<string>();

            var validRows = new List<AddPositionDto>();
            var errors = new List<string>();
            var lastRow = ws.LastRowUsed()?.RowNumber() ?? HeaderRow;

            for (int r = DataStartRow; r <= lastRow; r++)
            {
                var name = ws.Cell(r, 1).GetString().Trim();
                var salaryRaw = ws.Cell(r, 2).GetString().Trim();
                var description = ws.Cell(r, 3).GetString().Trim();

                if (string.IsNullOrWhiteSpace(name) && string.IsNullOrWhiteSpace(salaryRaw) && string.IsNullOrWhiteSpace(description))
                    continue;

                if (string.Equals(name, "Chức vụ mẫu", StringComparison.OrdinalIgnoreCase))
                    continue;

                var rowErrors = new List<string>();
                if (name.Length < 2)
                {
                    rowErrors.Add($"Ô A{r}: Tên chức vụ không hợp lệ (cần tối thiểu 2 ký tự)");
                }
                else
                {
                    var normName = name.ToLowerInvariant();
                    if (existingNames.Contains(normName))
                        rowErrors.Add($"Ô A{r}: Chức vụ '{name}' đã tồn tại trong hệ thống");
                    else if (!seenInFile.Add(normName))
                        rowErrors.Add($"Ô A{r}: Tên chức vụ '{name}' bị trùng lặp trong file Excel");
                }

                var salaryOk = TryParseDecimalCell(ws.Cell(r, 2), out var baseSalary);
                if (!salaryOk || baseSalary <= 0)
                    rowErrors.Add($"Ô B{r}: Mức lương chuẩn không hợp lệ (phải là số lớn hơn 0)");

                if (rowErrors.Count > 0)
                {
                    errors.Add($"Dòng {r}: {string.Join("; ", rowErrors)}.");
                    continue;
                }

                validRows.Add(new AddPositionDto
                {
                    PositionName = name,
                    BaseSalary = baseSalary,
                    Description = description
                });
            }

            return (validRows, errors);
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
    }
}
