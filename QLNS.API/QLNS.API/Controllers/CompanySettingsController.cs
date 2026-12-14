using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using QLNS.Core.Common;
using QLNS.Core.Dto;
using QLNS.Core.Interfaces.IService;
using QLNSCore.Entities;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace QLNS.API.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class CompanySettingsController : ControllerBase
    {
        private readonly ICompanySettingService _service;

        public CompanySettingsController(ICompanySettingService service)
        {
            _service = service;
        }

        [Authorize(Roles = RoleConstants.AllRoles)]
        [HttpGet]
        public async Task<ActionResult> GetSettings()
        {
            var data = await _service.GetSettingsAsync();
            return Ok(Result<CompanySettingDto>.Success(data));
        }

        [Authorize(Roles = RoleConstants.AdminOrHR)]
        [HttpPut]
        public async Task<ActionResult> UpdateSettings([FromBody] UpdateCompanySettingDto dto)
        {
            try
            {
                var data = await _service.UpdateSettingsAsync(dto);
                return Ok(Result<CompanySettingDto>.Success(data));
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(Result<string>.Failure(ex.Message));
            }
        }

        [Authorize(Roles = RoleConstants.AllRoles)]
        [HttpGet("shifts")]
        public async Task<ActionResult> GetShifts()
        {
            var data = await _service.GetShiftsAsync();
            return Ok(Result<IReadOnlyList<WorkShiftDto>>.Success(data));
        }

        [Authorize(Roles = RoleConstants.AdminOrHR)]
        [HttpPost("shifts")]
        public async Task<ActionResult> AddShift([FromBody] SaveWorkShiftDto dto)
        {
            try
            {
                var data = await _service.AddShiftAsync(dto);
                return Ok(Result<WorkShiftDto>.Success(data));
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(Result<string>.Failure(ex.Message));
            }
        }

        [Authorize(Roles = RoleConstants.AdminOrHR)]
        [HttpPut("shifts/{id}")]
        public async Task<ActionResult> UpdateShift(Guid id, [FromBody] SaveWorkShiftDto dto)
        {
            try
            {
                var data = await _service.UpdateShiftAsync(id, dto);
                return Ok(Result<WorkShiftDto>.Success(data));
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
        [HttpDelete("shifts/{id}")]
        public async Task<ActionResult> DeleteShift(Guid id)
        {
            try
            {
                await _service.DeleteShiftAsync(id);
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
    }
}
