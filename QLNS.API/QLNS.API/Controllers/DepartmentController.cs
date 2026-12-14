using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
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

        public DepartmentController(IDepartmentService departmentService)
        {
            _departmentService = departmentService;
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
    }
}
