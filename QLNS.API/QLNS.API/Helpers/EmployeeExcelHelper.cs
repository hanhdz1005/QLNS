using ClosedXML.Excel;
using QLNS.Core.Dto;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace QLNS.API.Helpers
{
    public static partial class EmployeeExcelHelper
    {
        private const int HeaderRow = 2;
        private const int DataStartRow = 3;
        private const int MaxValidationRow = 500;

        // Thứ tự 23 cột khớp 100% với 4 tab trong EmployeeFormModal.vue
        public static readonly string[] TemplateHeaders =
        {
            // Tab 1: Thông tin chung (1..11)
            "Họ và tên *",
            "Email công việc *",
            "Số điện thoại *",
            "Ngày sinh * (yyyy-MM-dd)",
            "Giới tính",
            "Trạng thái",
            "Phòng ban *",
            "Chức vụ *",
            "Ca làm việc *",
            "Ngày gia nhập * (yyyy-MM-dd)",
            "Địa chỉ thường trú / liên lạc",
            // Tab 2: CCCD & Thuế / BHXH (12..17)
            "Số CCCD / CMND",
            "Ngày cấp CCCD (yyyy-MM-dd)",
            "Nơi cấp CCCD",
            "Mã số thuế cá nhân",
            "Số sổ BHXH",
            "Số người phụ thuộc",
            // Tab 3: Tài khoản ngân hàng (18..20)
            "Số tài khoản ngân hàng",
            "Tên ngân hàng",
            "Chi nhánh ngân hàng",
            // Tab 4: Liên hệ khẩn cấp (21..23)
            "Người liên hệ khẩn cấp",
            "SĐT liên hệ khẩn cấp",
            "Mối quan hệ"
        };

        private static readonly (int StartCol, int EndCol, string Title, string HexColor)[] GroupSections =
        {
            (1, 11, "1. THÔNG TIN CHUNG", "#4338CA"),
            (12, 17, "2. CCCD & THUẾ / BHXH", "#0F766E"),
            (18, 20, "3. TÀI KHOẢN NGÂN HÀNG", "#B45309"),
            (21, 23, "4. LIÊN HỆ KHẨN CẤP", "#BE123C")
        };

        public static byte[] BuildTemplateBytes(
            IEnumerable<DepartmentDto> departments,
            IEnumerable<PositionDto> positions,
            IEnumerable<WorkShiftDto> shifts)
        {
            var deptList = departments.ToList();
            var posList = positions.ToList();
            var shiftList = shifts.ToList();

            using var wb = new XLWorkbook();
            var ws = wb.Worksheets.Add("Employees");
            var refWs = wb.Worksheets.Add("Reference");

            // Row 1: Group headers khớp 4 tab của modal
            foreach (var sec in GroupSections)
            {
                var range = ws.Range(1, sec.StartCol, 1, sec.EndCol);
                range.Merge();
                range.Value = sec.Title;
                range.Style.Font.Bold = true;
                range.Style.Font.FontSize = 11;
                range.Style.Font.FontColor = XLColor.White;
                range.Style.Fill.BackgroundColor = XLColor.FromHtml(sec.HexColor);
                range.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
                range.Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;
            }
            ws.Row(1).Height = 24;

            // Row 2: Column headers
            for (int i = 0; i < TemplateHeaders.Length; i++)
            {
                var cell = ws.Cell(HeaderRow, i + 1);
                cell.Value = TemplateHeaders[i];
                cell.Style.Font.Bold = true;
                cell.Style.Font.FontColor = XLColor.FromHtml("#0F172A");
                cell.Style.Fill.BackgroundColor = XLColor.FromHtml("#E2E8F0");
                cell.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
                cell.Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;
                cell.Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
                cell.Style.Border.OutsideBorderColor = XLColor.FromHtml("#CBD5E1");
            }
            ws.Row(HeaderRow).Height = 22;

            // Giữ số 0 ở đầu cho các cột số định danh / SĐT / tài khoản
            int[] textCols = { 3, 12, 15, 16, 18, 22 };
            foreach (var col in textCols)
                ws.Range(DataStartRow, col, MaxValidationRow, col).Style.NumberFormat.Format = "@";

            int[] dateCols = { 4, 10, 13 };
            foreach (var col in dateCols)
                ws.Range(DataStartRow, col, MaxValidationRow, col).Style.NumberFormat.Format = "yyyy-MM-dd";

            // Row 3: Dòng dữ liệu mẫu đầy đủ 23 trường
            var deptSample = deptList.FirstOrDefault()?.DepartmentName ?? "Phòng HR";
            var posSample = posList.FirstOrDefault()?.PositionName ?? "HR";
            var shiftSample = shiftList.FirstOrDefault()?.Name ?? "Ca hành chính";

            var sampleValues = new object[]
            {
                "Nguyễn Văn Mẫu",
                "mau.nv@gmail.com",
                "0912345678",
                "1998-05-20",
                "Nam",
                "Đang làm việc",
                deptSample,
                posSample,
                shiftSample,
                DateTime.Today.ToString("yyyy-MM-dd"),
                "123 Nguyễn Trãi, Thanh Xuân, Hà Nội",
                "001098012345",
                "2021-01-10",
                "Cục CS QLHC về TTXH",
                "8012345678",
                "7912345678",
                0,
                "19034567890123",
                "Techcombank",
                "Chi nhánh Hà Nội",
                "Nguyễn Văn Bố",
                "0987654321",
                "Bố"
            };

            for (int i = 0; i < sampleValues.Length; i++)
            {
                var cell = ws.Cell(DataStartRow, i + 1);
                cell.Value = textCols.Contains(i + 1)
                    ? sampleValues[i].ToString()
                    : XLCellValue.FromObject(sampleValues[i]);
                cell.Style.Font.Italic = true;
                cell.Style.Font.FontColor = XLColor.FromHtml("#475569");
                cell.Style.Fill.BackgroundColor = XLColor.FromHtml("#FEFCE8");
            }

            BuildReferenceSheet(refWs, deptList, posList, shiftList);

            // Gắn Dropdown Data Validation cho 5 ô chọn giống modal
            ApplyDropdown(ws, 5, refWs, 4, 2, 4);
            ApplyDropdown(ws, 6, refWs, 5, 2, 5);
            if (deptList.Count > 0) ApplyDropdown(ws, 7, refWs, 1, 2, deptList.Count + 1);
            if (posList.Count > 0) ApplyDropdown(ws, 8, refWs, 2, 2, posList.Count + 1);
            if (shiftList.Count > 0) ApplyDropdown(ws, 9, refWs, 3, 2, shiftList.Count + 1);

            ws.SheetView.FreezeRows(HeaderRow);
            ws.Columns().AdjustToContents();
            refWs.Columns().AdjustToContents();

            using var ms = new MemoryStream();
            wb.SaveAs(ms);
            return ms.ToArray();
        }

        private static void BuildReferenceSheet(
            IXLWorksheet refWs,
            List<DepartmentDto> departments,
            List<PositionDto> positions,
            List<WorkShiftDto> shifts)
        {
            string[] refHeaders =
            {
                "Phòng ban (DepartmentName)",
                "Chức vụ (PositionName)",
                "Ca làm việc (WorkShiftName)",
                "Giới tính",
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

            for (int i = 0; i < departments.Count; i++) refWs.Cell(i + 2, 1).Value = departments[i].DepartmentName;
            for (int i = 0; i < positions.Count; i++) refWs.Cell(i + 2, 2).Value = positions[i].PositionName;
            for (int i = 0; i < shifts.Count; i++) refWs.Cell(i + 2, 3).Value = shifts[i].Name;

            string[] genders = { "Nam", "Nữ", "Khác" };
            for (int i = 0; i < genders.Length; i++) refWs.Cell(i + 2, 4).Value = genders[i];

            string[] statuses = { "Đang làm việc", "Thử việc", "Tạm nghỉ", "Đã nghỉ việc" };
            for (int i = 0; i < statuses.Length; i++) refWs.Cell(i + 2, 5).Value = statuses[i];

            string[] notes =
            {
                "Các cột có dấu (*) là bắt buộc phải nhập.",
                "Dòng 3 (mau.nv@gmail.com) là dòng ví dụ mẫu, hệ thống sẽ tự động bỏ qua nếu giữ nguyên.",
                "Định dạng ngày hỗ trợ: yyyy-MM-dd hoặc dd/MM/yyyy.",
                "Mỗi nhân viên nhập thành công sẽ tự động được tạo tài khoản đăng nhập bằng Email (mật khẩu mặc định: 123456aA@).",
                "Không thay đổi tên hoặc thứ tự các cột tiêu đề ở dòng 2 của sheet Employees."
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
    }
}
