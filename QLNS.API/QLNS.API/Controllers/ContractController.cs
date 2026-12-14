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
    public class ContractController : ControllerBase
    {
        private readonly IContractService _contractService;
        private readonly IEmployeeService _employeeService;

        public ContractController(IContractService contractService, IEmployeeService employeeService)
        {
            _contractService = contractService;
            _employeeService = employeeService;
        }

        [Authorize(Roles = QLNS.Core.Common.RoleConstants.AdminOrHR)]
        [HttpGet]
        public async Task<ActionResult> GetAll()
        {
            var items = await _contractService.GetAllAsync();
            var data = new ListItems<ContractDto>
            {
                Items = items.ToList()
            };
            return Ok(Result<ListItems<ContractDto>>.Success(data));
        }

        [Authorize(Roles = QLNS.Core.Common.RoleConstants.AdminOrHR)]
        [HttpGet("filter")]
        public async Task<ActionResult> GetFilter(
            [FromQuery] int pageIndex = 1,
            [FromQuery] int pageSize = 10,
            [FromQuery] string? search = null)
        {
            var data = await _contractService.GetFilterAsync(pageIndex, pageSize, search);
            return Ok(Result<PagedResult<ContractDto>>.Success(data));
        }

        [Authorize(Roles = QLNS.Core.Common.RoleConstants.AdminOrHR)]
        [HttpGet("{id}")]
        public async Task<ActionResult> GetById(Guid id)
        {
            try
            {
                var data = await _contractService.GetByIdAsync(id);
                return Ok(Result<ContractDto>.Success(data));
            }
            catch (KeyNotFoundException ex)
            {
                return NotFound(Result<string>.Failure(ex.Message));
            }
        }

        [Authorize(Roles = QLNS.Core.Common.RoleConstants.AllRoles)]
        [HttpGet("employee/{employeeId}")]
        public async Task<ActionResult> GetByEmployeeId(Guid employeeId)
        {
            var items = await _contractService.GetByEmployeeIdAsync(employeeId);
            return Ok(Result<IEnumerable<ContractDto>>.Success(items));
        }

        [Authorize(Roles = QLNS.Core.Common.RoleConstants.AdminOrHR)]
        [HttpGet("expiring")]
        public async Task<ActionResult> GetExpiring([FromQuery] int days = 30)
        {
            var items = await _contractService.GetExpiringContractsAsync(days);
            return Ok(Result<IEnumerable<ContractDto>>.Success(items));
        }

        [Authorize(Roles = QLNS.Core.Common.RoleConstants.AdminOrHR)]
        [HttpPost]
        public async Task<ActionResult> Add([FromBody] AddContractDto dto)
        {
            try
            {
                var data = await _contractService.AddAsync(dto);
                return Ok(Result<ContractDto>.Success(data));
            }
            catch (KeyNotFoundException ex)
            {
                return NotFound(Result<string>.Failure(ex.Message));
            }
            catch (Exception ex)
            {
                return StatusCode(500, Result<string>.Failure(ex.Message));
            }
        }

        [Authorize(Roles = QLNS.Core.Common.RoleConstants.AdminOrHR)]
        [HttpPut("{id}")]
        public async Task<ActionResult> Update(Guid id, [FromBody] AddContractDto dto)
        {
            try
            {
                var data = await _contractService.UpdateAsync(id, dto);
                return Ok(Result<ContractDto>.Success(data));
            }
            catch (KeyNotFoundException ex)
            {
                return NotFound(Result<string>.Failure(ex.Message));
            }
            catch (Exception ex)
            {
                return StatusCode(500, Result<string>.Failure(ex.Message));
            }
        }

        [Authorize(Roles = QLNS.Core.Common.RoleConstants.AdminOrHR)]
        [HttpDelete("{id}")]
        public async Task<ActionResult> Delete(Guid id)
        {
            try
            {
                await _contractService.DeleteAsync(id);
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
            var bytes = ContractExcelHelper.BuildTemplateBytes(employees);
            return File(
                bytes,
                "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
                "Mau_nhap_danh_sach_hop_dong.xlsx");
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
                var existingContracts = await _contractService.GetAllAsync();
                using var stream = file.OpenReadStream();
                var (validRows, errors) = ContractExcelHelper.ParseAndValidateExcel(stream, employees, existingContracts);

                if (validRows.Count == 0 && errors.Count == 0)
                    return BadRequest(Result<string>.Failure("File Excel không có dữ liệu hợp đồng nào để nhập.", errorCode: "EMPTY_EXCEL"));

                int imported = 0;
                foreach (var dto in validRows)
                {
                    try
                    {
                        await _contractService.AddAsync(dto);
                        imported++;
                    }
                    catch (Exception ex)
                    {
                        errors.Add($"{dto.ContractNumber}: {ex.Message}");
                    }
                }

                var result = new ExcelImportResultDto
                {
                    ImportedCount = imported,
                    SkippedCount = errors.Count,
                    Errors = errors
                };
                return Ok(Result<ExcelImportResultDto>.Success(result, $"Đã nhập thành công {imported} hợp đồng."));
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
