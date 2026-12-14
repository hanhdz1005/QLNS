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
    public class PositionController : ControllerBase
    {
        private readonly IPositionService _service;

        public PositionController(IPositionService service)
        {
            _service = service;
        }

        [Authorize(Roles = RoleConstants.AllRoles)]
        [HttpGet]
        public async Task<ActionResult> GetAll()
        {
            var items = await _service.GetAllAsync();
            var data = new ListItems<PositionDto>
            {
                Items = items.ToList()
            };
            return Ok(Result<ListItems<PositionDto>>.Success(data));
        }

        [Authorize(Roles = RoleConstants.AdminOrHR)]
        [HttpGet("filter")]
        public async Task<ActionResult> GetFilter(
            [FromQuery] int pageIndex = 1,
            [FromQuery] int pageSize = 5,
            [FromQuery] string? search = null)
        {
            var data = await _service.GetFilterAsync(pageIndex, pageSize, search);
            return Ok(Result<PagedResult<PositionDto>>.Success(data));
        }

        [Authorize(Roles = RoleConstants.AdminOrHR)]
        [HttpGet("{id}")]
        public async Task<ActionResult> GetById(Guid id)
        {
            try
            {
                var data = await _service.GetByIdAsync(id);
                return Ok(Result<PositionDto>.Success(data));
            }
            catch (KeyNotFoundException ex)
            {
                return NotFound(Result<string>.Failure(ex.Message));
            }
        }

        [Authorize(Roles = RoleConstants.AdminOrHR)]
        [HttpPost]
        public async Task<ActionResult> Add(AddPositionDto dto)
        {
            try
            {
                var data = await _service.AddAsync(dto);
                return Ok(Result<PositionDto>.Success(data));
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(Result<string>.Failure(ex.Message));
            }
            catch (Exception ex)
            {
                return StatusCode(500, Result<string>.Failure(ex.Message));
            }
        }

        [Authorize(Roles = RoleConstants.AdminOrHR)]
        [HttpPut("{id}")]
        public async Task<ActionResult> Update(Guid id, AddPositionDto dto)
        {
            try
            {
                var data = await _service.UpdateAsync(id, dto);
                return Ok(Result<PositionDto>.Success(data));
            }
            catch (KeyNotFoundException ex)
            {
                return NotFound(Result<string>.Failure(ex.Message));
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(Result<string>.Failure(ex.Message));
            }
        }

        [Authorize(Roles = RoleConstants.AdminOrHR)]
        [HttpDelete("{id}")]
        public async Task<ActionResult> Delete(Guid id)
        {
            try
            {
                await _service.DeleteAsync(id);
                return Ok(Result<bool>.Success(true));
            }
            catch (KeyNotFoundException ex)
            {
                return NotFound(Result<string>.Failure(ex.Message));
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(Result<string>.Failure(ex.Message));
            }
        }

        [Authorize(Roles = RoleConstants.AdminOrHR)]
        [HttpGet("excel-template")]
        public async Task<ActionResult> DownloadExcelTemplate()
        {
            var positions = await _service.GetAllAsync();
            var bytes = PositionExcelHelper.BuildTemplateBytes(positions);
            return File(
                bytes,
                "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
                "Mau_nhap_danh_sach_chuc_vu.xlsx");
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
                var existingPositions = await _service.GetAllAsync();
                using var stream = file.OpenReadStream();
                var (validRows, errors) = PositionExcelHelper.ParseAndValidateExcel(stream, existingPositions);

                if (validRows.Count == 0 && errors.Count == 0)
                    return BadRequest(Result<string>.Failure("File Excel không có dữ liệu chức vụ nào để nhập.", errorCode: "EMPTY_EXCEL"));

                int imported = 0;
                foreach (var dto in validRows)
                {
                    try
                    {
                        await _service.AddAsync(dto);
                        imported++;
                    }
                    catch (Exception ex)
                    {
                        errors.Add($"{dto.PositionName}: {ex.Message}");
                    }
                }

                var result = new ExcelImportResultDto
                {
                    ImportedCount = imported,
                    SkippedCount = errors.Count,
                    Errors = errors
                };
                return Ok(Result<ExcelImportResultDto>.Success(result, $"Đã nhập thành công {imported} chức vụ."));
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
