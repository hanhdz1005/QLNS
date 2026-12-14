using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using QLNS.API.Extension;
using QLNS.Core.Common;
using QLNS.Core.Dto;
using QLNS.Core.Interfaces.IService;
using QLNSCore.Entities;
using System;
using System.Collections.Generic;
using System.Security.Claims;
using System.Threading.Tasks;

namespace QLNS.API.Controllers
{
    [Authorize(Roles = RoleConstants.ApproverRoles)]
    [Route("api/[controller]")]
    [ApiController]
    public class LeaveApprovalController : ControllerBase
    {
        private readonly ILeaveApprovalService _service;

        public LeaveApprovalController(ILeaveApprovalService service)
        {
            _service = service;
        }

        [HttpGet("pending")]
        public async Task<ActionResult> GetPending(
            [FromQuery] int pageIndex = 1,
            [FromQuery] int pageSize = 10)
        {
            var identifier = User.GetUserIdentifier();
            var isAdmin = User.IsInRole(RoleConstants.Admin);
            var isHR = User.IsInRole(RoleConstants.HR);
            var data = await _service.GetPendingApprovalsAsync(pageIndex, pageSize, identifier, isAdmin, isHR);
            return Ok(Result<PagedResult<LeaveRequestDto>>.Success(data));
        }

        [HttpPost("{id}/approve")]
        public async Task<ActionResult> Approve(Guid id)
        {
            try
            {
                var approvedBy = User.FindFirst(ClaimTypes.GivenName)?.Value ?? User.GetUserIdentifier() ?? "Admin";
                var identifier = User.GetUserIdentifier();
                var isAdmin = User.IsInRole(RoleConstants.Admin);
                var isHR = User.IsInRole(RoleConstants.HR);
                var data = await _service.ApproveAsync(id, approvedBy, identifier, isAdmin, isHR);
                return Ok(Result<LeaveRequestDto>.Success(data));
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

        [HttpPost("{id}/reject")]
        public async Task<ActionResult> Reject(Guid id)
        {
            try
            {
                var rejectedBy = User.FindFirst(ClaimTypes.GivenName)?.Value ?? User.GetUserIdentifier() ?? "Admin";
                var identifier = User.GetUserIdentifier();
                var isAdmin = User.IsInRole(RoleConstants.Admin);
                var isHR = User.IsInRole(RoleConstants.HR);
                var data = await _service.RejectAsync(id, rejectedBy, identifier, isAdmin, isHR);
                return Ok(Result<LeaveRequestDto>.Success(data));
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
