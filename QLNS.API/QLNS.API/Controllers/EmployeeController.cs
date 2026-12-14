using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using QLNS.Core.Interfaces.IService;
using QLNS.Core.Dto;
using QLNSCore.Entities;
using Microsoft.AspNetCore.Authorization;
using System.Security.Claims;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using QLNS.API.Extension;
using QLNS.API.Helpers;
using QLNS.Core.Common;

namespace QLNS.API.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class EmployeeController : ControllerBase
    {
        private readonly IEmployeeService _employeeService;
        private readonly IDepartmentService _departmentService;
        private readonly IPositionService _positionService;
        private readonly ICompanySettingService _settingService;

        public EmployeeController(
            IEmployeeService employeeService,
            IDepartmentService departmentService,
            IPositionService positionService,
            ICompanySettingService settingService)
        {
            _employeeService = employeeService;
            _departmentService = departmentService;
            _positionService = positionService;
            _settingService = settingService;
        }

        [Authorize(Roles = QLNS.Core.Common.RoleConstants.AttendanceViewAllRoles)]
        [HttpGet]
        public async Task<ActionResult> GetAll()
        {
            var employees = await _employeeService.GetAllAsync();
            var data = new ListItems<EmployeeDto>
            {
                Items = employees.ToList()
            };

            var result = Result<ListItems<EmployeeDto>>.Success(data);
            return Ok(result);
        }

        [Authorize(Roles = QLNS.Core.Common.RoleConstants.AttendanceViewAllRoles)]
        [HttpGet("filter")]
        public async Task<ActionResult> GetFilter(
            [FromQuery] int pageIndex = 1,
            [FromQuery] int pageSize = 5,
            [FromQuery] string? search = null)
        {
            var data = await _employeeService.GetFilterAsync(pageIndex, pageSize, search);
            return Ok(Result<PagedResult<EmployeeDto>>.Success(data));
        }

        // Endpoint xem hồ sơ cá nhân của nhân viên đang đăng nhập (Employee Self-Service)
        [Authorize(Roles = QLNS.Core.Common.RoleConstants.AllRoles)]
        [HttpGet("profile/me")]
        public async Task<ActionResult> GetMyProfile()
        {
            var userIdentifier = User.GetUserIdentifier();

            if (string.IsNullOrEmpty(userIdentifier))
                return Unauthorized(Result<string>.Failure("Không xác định được danh tính người dùng.", errorCode: "UNAUTHORIZED"));

            try
            {
                var data = await _employeeService.GetProfileAsync(userIdentifier);
                return Ok(Result<EmployeeDto>.Success(data));
            }
            catch (KeyNotFoundException ex)
            {
                return NotFound(Result<string>.Failure(ex.Message));
            }
        }

        [Authorize(Roles = QLNS.Core.Common.RoleConstants.AttendanceViewAllRoles)]
        [HttpGet("{id}")]
        public async Task<ActionResult> GetById(Guid id)
        {
            try
            {
                var data = await _employeeService.GetByIdAsync(id);
                return Ok(Result<EmployeeDto>.Success(data));
            }
            catch (KeyNotFoundException ex)
            {
                return NotFound(Result<string>.Failure(ex.Message));
            }
        }

        [Authorize(Roles = QLNS.Core.Common.RoleConstants.AdminOrHR)]
        [HttpPost]
        public async Task<ActionResult> Add(AddEmployeeDto dto)
        {
            try
            {
                var data = await _employeeService.AddAsync(dto);
                return Ok(Result<EmployeeDto>.Success(data));
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(Result<bool>.Failure(ex.Message));
            }
            catch (KeyNotFoundException ex)
            {
                return NotFound(Result<string>.Failure(ex.Message));
            }
            catch (Exception ex)
            {
                var detail = ex.InnerException?.Message ?? ex.Message;
                return StatusCode(500, Result<string>.Failure(detail));
            }
        }

        [Authorize(Roles = QLNS.Core.Common.RoleConstants.AdminOrHR)]
        [HttpPut("{id}")]
        public async Task<ActionResult> Update(Guid id, AddEmployeeDto dto)
        {
            try
            {
                var data = await _employeeService.UpdateAsync(id, dto);
                return Ok(Result<EmployeeDto>.Success(data));
            }
            catch (KeyNotFoundException ex)
            {
                return NotFound(Result<bool>.Failure(ex.Message));
            }
        }

        [Authorize(Roles = QLNS.Core.Common.RoleConstants.AdminOrHR)]
        [HttpDelete("{id}")]
        public async Task<ActionResult> Delete(Guid id)
        {
            try
            {
                await _employeeService.DeleteAsync(id);
                return Ok(Result<bool>.Success(true));
            }
            catch (KeyNotFoundException ex)
            {
                return NotFound(Result<bool>.Failure(ex.Message));
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(Result<bool>.Failure(ex.Message));
            }
        }

        [Authorize(Roles = RoleConstants.AdminOrHR)]
        [HttpGet("excel-template")]
        public async Task<ActionResult> DownloadExcelTemplate()
        {
            var departments = await _departmentService.GetAllAsync();
            var positions = await _positionService.GetAllAsync();
            var shifts = await _settingService.GetShiftsAsync();

            var bytes = EmployeeExcelHelper.BuildTemplateBytes(departments, positions, shifts);
            return File(
                bytes,
                "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
                "Mau_nhap_danh_sach_nhan_vien.xlsx");
        }

        [Authorize(Roles = RoleConstants.AdminOrHR)]
        [HttpPost("import-excel")]
        public async Task<ActionResult> ImportFromExcel(IFormFile file)
        {
            if (file == null || file.Length == 0)
                return BadRequest(Result<string>.Failure("Vui lòng chọn file Excel để tải lên.", errorCode: "INVALID_EXCEL_FORMAT"));

            if (!file.FileName.EndsWith(".xlsx", StringComparison.OrdinalIgnoreCase))
                return BadRequest(Result<string>.Failure("File không đúng định dạng (.xlsx). Vui lòng dùng file mẫu Excel.", errorCode: "INVALID_EXCEL_FORMAT"));

            try
            {
                var departments = await _departmentService.GetAllAsync();
                var positions = await _positionService.GetAllAsync();
                var shifts = await _settingService.GetShiftsAsync();

                using var stream = file.OpenReadStream();
                var (validRows, errors) = EmployeeExcelHelper.ParseAndValidateExcel(stream, departments, positions, shifts);

                if (validRows.Count == 0 && errors.Count == 0)
                    return BadRequest(Result<string>.Failure("File Excel không có dữ liệu nhân viên nào để nhập.", errorCode: "EMPTY_EXCEL"));

                int imported = 0;
                foreach (var dto in validRows)
                {
                    try
                    {
                        await _employeeService.AddAsync(dto);
                        imported++;
                    }
                    catch (Exception ex)
                    {
                        errors.Add($"{dto.FullName} ({dto.Email}): {ex.Message}");
                    }
                }

                var result = new ExcelImportResultDto
                {
                    ImportedCount = imported,
                    SkippedCount = errors.Count,
                    Errors = errors
                };

                return Ok(Result<ExcelImportResultDto>.Success(result, $"Đã nhập thành công {imported} nhân viên."));
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(Result<string>.Failure(ex.Message, errorCode: "INVALID_EXCEL_FORMAT"));
            }
            catch (Exception)
            {
                return BadRequest(Result<string>.Failure("File Excel không hợp lệ hoặc bị hỏng định dạng. Vui lòng dùng đúng file mẫu.", errorCode: "INVALID_EXCEL_FORMAT"));
            }
        }
    }
}