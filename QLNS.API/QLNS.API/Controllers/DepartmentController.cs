using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using QLNS.API.Helpers;
using QLNS.Core.Common;
using QLNS.Core.Dto;
using QLNS.Core.Interfaces.IService;
using QLNSCore.Entities;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace QLNS.API.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class DepartmentController : ControllerBase
    {
        private readonly IDepartmentService _departmentService;
        private readonly IEmployeeService _employeeService;

        public DepartmentController(IDepartmentService departmentService, IEmployeeService employeeService)
        {
            _departmentService = departmentService;
            _employeeService = employeeService;
        }

        [Authorize(Roles = RoleConstants.AllRoles)]
        [HttpGet]
        public async Task<ActionResult> GetAll()
        {
            var departments = await _departmentService.GetAllAsync();
            var data = new ListItems<DepartmentDto>
            {
                Items = departments.ToList()
            };
            return Ok(Result<ListItems<DepartmentDto>>.Success(data));
        }

        [Authorize(Roles = RoleConstants.AdminOrHR)]
        [HttpGet("filter")]
        public async Task<ActionResult> GetFilter(
            [FromQuery] int pageIndex = 1,
            [FromQuery] int pageSize = 5,
            [FromQuery] string? search = null)
        {
            var data = await _departmentService.GetFilterAsync(pageIndex, pageSize, search);
            return Ok(Result<PagedResult<DepartmentDto>>.Success(data));
        }

        [Authorize(Roles = RoleConstants.AdminOrHR)]
        [HttpGet("{id}")]
        public async Task<ActionResult<Department>> GetDepartmentById(Guid id)
        {
            try
            {
                var data = await _departmentService.GetByIdAsync(id);
                return Ok(Result<DepartmentDto>.Success(data));
            }
            catch (KeyNotFoundException ex)
            {
                return NotFound(Result<string>.Failure(ex.Message));
            }
        }

        [Authorize(Roles = RoleConstants.AdminOrHR)]
        [HttpPost]
        public async Task<ActionResult> AddDepartment(AddDepartmentDto department)
        {
            try
            {
                var data = await _departmentService.AddAsync(department);
                return Ok(Result<DepartmentDto>.Success(data));
            }
            catch (KeyNotFoundException ex)
            {
                return NotFound(Result<string>.Failure(ex.Message));
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(Result<bool>.Failure(ex.Message));
            }
        }

        [Authorize(Roles = RoleConstants.AdminOrHR)]
        [HttpPut("{id}")]
        public async Task<ActionResult> UpdateById(Guid id, AddDepartmentDto department)
        {
            try
            {
                var data = await _departmentService.UpdateAsync(id, department);
                return Ok(Result<DepartmentDto>.Success(data));
            }
            catch (KeyNotFoundException ex)
            {
                return NotFound(Result<bool>.Failure(ex.Message));
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(Result<string>.Failure(ex.Message));
            }
        }

        [Authorize(Roles = RoleConstants.AdminOrHR)]
        [HttpDelete("{id}")]
        public async Task<ActionResult> DeleteById(Guid id)
        {
            try
            {
                await _departmentService.DeleteAsync(id);
                return Ok(Result<bool>.Success(true));
            }
            catch (KeyNotFoundException ex)
            {
                return NotFound(Result<bool>.Failure(ex.Message));
            }
        }

        [Authorize(Roles = RoleConstants.AdminOrHR)]
        [HttpGet("excel-template")]
        public async Task<ActionResult> DownloadExcelTemplate()
        {
            var employees = await _employeeService.GetAllAsync();
            var bytes = DepartmentExcelHelper.BuildTemplateBytes(employees);
            return File(
                bytes,
                "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
                "Mau_nhap_danh_sach_phong_ban.xlsx");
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
                var employees = await _employeeService.GetAllAsync();
                var existingDepartments = await _departmentService.GetAllAsync();
                using var stream = file.OpenReadStream();
                var (validRows, errors) = DepartmentExcelHelper.ParseAndValidateExcel(stream, employees, existingDepartments);

                if (validRows.Count == 0 && errors.Count == 0)
                    return BadRequest(Result<string>.Failure("File Excel không có dữ liệu phòng ban nào để nhập.", errorCode: "EMPTY_EXCEL"));

                int imported = 0;
                foreach (var dto in validRows)
                {
                    try
                    {
                        await _departmentService.AddAsync(dto);
                        imported++;
                    }
                    catch (Exception ex)
                    {
                        errors.Add($"{dto.DepartmentName}: {ex.Message}");
                    }
                }

                var result = new ExcelImportResultDto
                {
                    ImportedCount = imported,
                    SkippedCount = errors.Count,
                    Errors = errors
                };
                return Ok(Result<ExcelImportResultDto>.Success(result, $"Đã nhập thành công {imported} phòng ban."));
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
