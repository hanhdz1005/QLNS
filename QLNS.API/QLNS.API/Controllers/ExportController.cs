using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using QLNS.Core.Common;
using QLNS.Core.Interfaces.IService;
using System;
using System.Linq;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Threading.Tasks;

namespace QLNS.API.Controllers
{
    [Authorize(Roles = RoleConstants.AdminOrHR)]
    [Route("api/[controller]")]
    [ApiController]
    public class ExportController : ControllerBase
    {
        private readonly IReportService _reportService;
        private readonly IEmployeeService _employeeService;

        public ExportController(IReportService reportService, IEmployeeService employeeService)
        {
            _reportService = reportService;
            _employeeService = employeeService;
        }

        private static string EscapeCsv(object? value)
        {
            var str = value?.ToString() ?? string.Empty;
            if (str.Contains(',') || str.Contains('"') || str.Contains('\n') || str.Contains('\r'))
            {
                return $"\"{str.Replace("\"", "\"\"")}\"";
            }
            return str;
        }

        private static byte[] ToUtf8WithBom(string content)
        {
            var preamble = Encoding.UTF8.GetPreamble();
            var body = Encoding.UTF8.GetBytes(content);
            var bytes = new byte[preamble.Length + body.Length];
            Buffer.BlockCopy(preamble, 0, bytes, 0, preamble.Length);
            Buffer.BlockCopy(body, 0, bytes, preamble.Length, body.Length);
            return bytes;
        }

        [HttpGet("employee-csv")]
        public async Task<ActionResult> ExportEmployeeCsv()
        {
            var employees = await _employeeService.GetAllAsync();

            var sb = new StringBuilder();
            sb.AppendLine("Mã NV,Họ và tên,Email công việc,Số điện thoại,Ngày sinh,Giới tính,Trạng thái,Phòng ban,Chức vụ,Ca làm việc,Ngày gia nhập,Địa chỉ,Số CCCD/CMND,Ngày cấp CCCD,Nơi cấp CCCD,Mã số thuế,Số sổ BHXH,Số người phụ thuộc,Số TK ngân hàng,Tên ngân hàng,Chi nhánh ngân hàng,Người liên hệ khẩn cấp,SĐT liên hệ khẩn cấp,Mối quan hệ");

            foreach (var emp in employees)
            {
                var cells = new[]
                {
                    EscapeCsv(emp.Code),
                    EscapeCsv(emp.FullName),
                    EscapeCsv(emp.Email),
                    EscapeCsv(emp.PhoneNumber),
                    EscapeCsv(emp.DateOfBirth.ToString("yyyy-MM-dd")),
                    EscapeCsv(emp.Gender),
                    EscapeCsv(emp.Status),
                    EscapeCsv(emp.DepartmentName),
                    EscapeCsv(emp.PositionName),
                    EscapeCsv(emp.WorkShiftName ?? string.Empty),
                    EscapeCsv(emp.JoinDate.ToString("yyyy-MM-dd")),
                    EscapeCsv(emp.Address),
                    EscapeCsv(emp.CitizenId ?? string.Empty),
                    EscapeCsv(emp.CitizenIdIssueDate?.ToString("yyyy-MM-dd") ?? string.Empty),
                    EscapeCsv(emp.CitizenIdIssuePlace ?? string.Empty),
                    EscapeCsv(emp.TaxCode ?? string.Empty),
                    EscapeCsv(emp.SocialInsuranceNumber ?? string.Empty),
                    EscapeCsv(emp.DependentsCount),
                    EscapeCsv(emp.BankAccountNumber ?? string.Empty),
                    EscapeCsv(emp.BankName ?? string.Empty),
                    EscapeCsv(emp.BankBranch ?? string.Empty),
                    EscapeCsv(emp.EmergencyContactName ?? string.Empty),
                    EscapeCsv(emp.EmergencyContactPhone ?? string.Empty),
                    EscapeCsv(emp.EmergencyContactRelationship ?? string.Empty)
                };
                sb.AppendLine(string.Join(",", cells));
            }

            return File(ToUtf8WithBom(sb.ToString()), "text/csv; charset=utf-8", $"Danh_sach_nhan_vien_{DateTime.Now:yyyyMMdd}.csv");
        }

        [HttpGet("salary-csv")]
        public async Task<ActionResult> ExportSalaryCsv([FromQuery] int month, [FromQuery] int year)
        {
            var report = await _reportService.GetSalaryReportAsync(month, year);

            var sb = new StringBuilder();
            sb.AppendLine("Loại báo cáo,Tháng,Năm,Tổng số nhân viên,Tổng lương cơ bản,Tổng lương thực nhận dự kiến,Lương TB dự kiến,Lương cao nhất,Lương thấp nhất");
            sb.AppendLine(string.Join(",",
                EscapeCsv("Bảng lương dự kiến"),
                month,
                year,
                report.TotalRecords,
                report.TotalBasicSalary,
                report.TotalNetSalary,
                report.AverageNetSalary,
                report.MaxSalary,
                report.MinSalary));

            return File(ToUtf8WithBom(sb.ToString()), "text/csv; charset=utf-8", $"Bang_luong_du_kien_thang_{month}_{year}.csv");
        }

        [HttpGet("leave-csv")]
        public async Task<ActionResult> ExportLeaveCsv([FromQuery] DateOnly fromDate, [FromQuery] DateOnly toDate)
        {
            var report = await _reportService.GetLeaveReportAsync(fromDate, toDate);

            var sb = new StringBuilder();
            sb.AppendLine("Từ ngày,Đến ngày,Tổng đơn,Chờ duyệt,Đã duyệt,Từ chối,Đã hủy");
            sb.AppendLine($"{fromDate:yyyy-MM-dd},{toDate:yyyy-MM-dd},{report.TotalRequests},{report.Pending},{report.Approved},{report.Rejected},{report.Cancelled}");

            return File(ToUtf8WithBom(sb.ToString()), "text/csv; charset=utf-8", $"Bao_cao_nghi_phep_{fromDate:yyyyMMdd}_{toDate:yyyyMMdd}.csv");
        }

        [HttpGet("dashboard-json")]
        public async Task<ActionResult> ExportDashboardJson()
        {
            var dashboard = await _reportService.GetDashboardAsync();
            var json = JsonSerializer.Serialize(dashboard, new JsonSerializerOptions
            {
                WriteIndented = true,
                Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
            });
            return File(ToUtf8WithBom(json), "application/json; charset=utf-8", $"dashboard_{DateTime.Now:yyyyMMdd}.json");
        }
    }
}
