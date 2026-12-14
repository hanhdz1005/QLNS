using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using QLNS.Core.Common;
using QLNS.Core.Dto;
using QLNSCore.Entities;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Claims;
using System.Threading.Tasks;

namespace QLNS.API.Controllers
{
    [Authorize(Roles = RoleConstants.AdminOrHR)]
    [Route("api/[controller]")]
    [ApiController]
    public class RoleController : ControllerBase
    {
        private readonly RoleManager<AppRole> _roleManager;
        private readonly UserManager<AppUser> _userManager;

        public RoleController(RoleManager<AppRole> roleManager, UserManager<AppUser> userManager)
        {
            _roleManager = roleManager;
            _userManager = userManager;
        }

        private bool IsCallerAdmin => User.IsInRole(RoleConstants.Admin);

        private static int GetBranchOrder(string? branch) => branch switch
        {
            RoleConstants.BranchAdmin => 0,
            RoleConstants.BranchHR => 1,
            RoleConstants.BranchDepartmentManager => 2,
            _ => 3
        };

        [HttpGet]
        public async Task<ActionResult> GetAllRoles()
        {
            var roles = await _roleManager.Roles.ToListAsync();
            var users = await _userManager.Users.Select(u => u.Role).ToListAsync();

            var countByRole = users
                .GroupBy(r => (r ?? RoleConstants.Employee).Trim(), StringComparer.OrdinalIgnoreCase)
                .ToDictionary(g => g.Key, g => g.Count(), StringComparer.OrdinalIgnoreCase);

            var items = roles
                .OrderBy(r => GetBranchOrder(r.Branch))
                .ThenByDescending(r => r.IsSystemRequired)
                .ThenBy(r => r.Name)
                .Select(r => new RoleItemDto
                {
                    Id = r.Id,
                    Name = r.Name ?? string.Empty,
                    DisplayName = string.IsNullOrWhiteSpace(r.DisplayName) ? (r.Name ?? string.Empty) : r.DisplayName,
                    Branch = string.IsNullOrWhiteSpace(r.Branch) ? RoleConstants.BranchEmployee : r.Branch,
                    Description = r.Description,
                    IsSystemRequired = r.IsSystemRequired || RoleConstants.MandatoryRoles.Any(m => string.Equals(m, r.Name, StringComparison.OrdinalIgnoreCase)),
                    UserCount = countByRole.TryGetValue(r.Name ?? string.Empty, out var cnt) ? cnt : 0
                })
                .ToList();

            return Ok(Result<ListItems<RoleItemDto>>.Success(new ListItems<RoleItemDto> { Items = items }));
        }

        [HttpPost]
        public async Task<ActionResult> CreateRole([FromBody] CreateRoleDto dto)
        {
            if (dto == null || string.IsNullOrWhiteSpace(dto.Name))
                return BadRequest(Result<bool>.Failure("Tên mã vai trò không được để trống."));

            var trimmedName = dto.Name.Trim();
            var branch = (dto.Branch ?? string.Empty).Trim();

            if (!RoleConstants.CustomizableBranches.Any(b => string.Equals(b, branch, StringComparison.OrdinalIgnoreCase)))
            {
                return BadRequest(Result<bool>.Failure("Chỉ cho phép tạo vai trò tùy chỉnh trong nhánh Trưởng phòng ban (DepartmentManager) hoặc Nhân viên (Employee)."));
            }

            var normalizedBranch = RoleConstants.CustomizableBranches
                .First(b => string.Equals(b, branch, StringComparison.OrdinalIgnoreCase));

            if (await _roleManager.RoleExistsAsync(trimmedName))
                return BadRequest(Result<bool>.Failure("Vai trò này đã tồn tại trong hệ thống."));

            var appRole = new AppRole(trimmedName)
            {
                Branch = normalizedBranch,
                DisplayName = string.IsNullOrWhiteSpace(dto.DisplayName) ? trimmedName : dto.DisplayName.Trim(),
                Description = string.IsNullOrWhiteSpace(dto.Description) ? null : dto.Description.Trim(),
                IsSystemRequired = false
            };

            var result = await _roleManager.CreateAsync(appRole);
            if (!result.Succeeded)
                return BadRequest(Result<bool>.Failure(string.Join(", ", result.Errors.Select(e => e.Description))));

            var created = new RoleItemDto
            {
                Id = appRole.Id,
                Name = appRole.Name ?? trimmedName,
                DisplayName = appRole.DisplayName,
                Branch = appRole.Branch,
                Description = appRole.Description,
                IsSystemRequired = false,
                UserCount = 0
            };

            return Ok(Result<RoleItemDto>.Success(created));
        }

        [HttpPut("{id}")]
        public async Task<ActionResult> UpdateRole(string id, [FromBody] UpdateRoleDto dto)
        {
            var role = await _roleManager.FindByIdAsync(id);
            if (role == null)
                return NotFound(Result<bool>.Failure("Không tìm thấy vai trò."));

            var isMandatory = role.IsSystemRequired
                || RoleConstants.MandatoryRoles.Any(m => string.Equals(m, role.Name, StringComparison.OrdinalIgnoreCase));

            if (isMandatory)
                return BadRequest(Result<bool>.Failure("Không thể chỉnh sửa các vai trò mặc định của hệ thống (Admin, HR, Trưởng phòng ban, Nhân viên)."));

            if (string.IsNullOrWhiteSpace(dto.DisplayName))
                return BadRequest(Result<bool>.Failure("Tên hiển thị không được để trống."));

            role.DisplayName = dto.DisplayName.Trim();
            role.Description = string.IsNullOrWhiteSpace(dto.Description) ? null : dto.Description.Trim();

            var result = await _roleManager.UpdateAsync(role);
            if (!result.Succeeded)
                return BadRequest(Result<bool>.Failure(string.Join(", ", result.Errors.Select(e => e.Description))));

            return Ok(Result<bool>.Success(true));
        }

        [HttpDelete("{roleName}")]
        public async Task<ActionResult> DeleteRole(string roleName)
        {
            var role = await _roleManager.FindByNameAsync(roleName);
            if (role == null)
                return NotFound(Result<bool>.Failure("Không tìm thấy vai trò."));

            var isMandatory = role.IsSystemRequired
                || RoleConstants.MandatoryRoles.Any(m => string.Equals(m, role.Name, StringComparison.OrdinalIgnoreCase));

            if (isMandatory)
                return BadRequest(Result<bool>.Failure("Không thể xóa các vai trò mặc định của hệ thống (Admin, HR, Trưởng phòng ban, Nhân viên)."));

            var assignedCount = await _userManager.Users
                .CountAsync(u => u.Role == role.Name);
            if (assignedCount > 0)
                return BadRequest(Result<bool>.Failure($"Không thể xóa vai trò đang có {assignedCount} tài khoản sử dụng. Vui lòng chuyển vai trò cho các tài khoản trước."));

            var result = await _roleManager.DeleteAsync(role);
            if (!result.Succeeded)
                return BadRequest(Result<bool>.Failure(string.Join(", ", result.Errors.Select(e => e.Description))));

            return Ok(Result<bool>.Success(true));
        }

        [HttpGet("users")]
        public async Task<ActionResult> GetAllUsers()
        {
            var users = await _userManager.Users.ToListAsync();
            var rolesMap = (await _roleManager.Roles.ToListAsync())
                .Where(r => r.Name != null)
                .ToDictionary(r => r.Name!, r => r, StringComparer.OrdinalIgnoreCase);

            var userDtos = users.Select(u =>
            {
                var rName = string.IsNullOrWhiteSpace(u.Role) ? RoleConstants.Employee : u.Role.Trim();
                rolesMap.TryGetValue(rName, out var roleMeta);
                return new UserInfoDto
                {
                    Id = u.Id,
                    UserName = u.UserName ?? string.Empty,
                    Email = u.Email ?? string.Empty,
                    DisplayName = u.DisplayName ?? string.Empty,
                    Role = rName,
                    RoleDisplayName = !string.IsNullOrWhiteSpace(roleMeta?.DisplayName) ? roleMeta.DisplayName : rName,
                    RoleBranch = !string.IsNullOrWhiteSpace(roleMeta?.Branch) ? roleMeta.Branch : RoleConstants.BranchEmployee
                };
            }).ToList();

            return Ok(Result<ListItems<UserInfoDto>>.Success(new ListItems<UserInfoDto> { Items = userDtos }));
        }

        [HttpPost("assign-role")]
        public async Task<ActionResult> AssignRole([FromBody] AssignRoleDto dto)
        {
            var user = await _userManager.FindByEmailAsync(dto.Email);
            if (user == null)
                return NotFound(Result<bool>.Failure("Không tìm thấy tài khoản."));

            return await PerformRoleAssignmentAsync(user, dto.Role);
        }

        [HttpPut("user-role")]
        public async Task<ActionResult> UpdateUserRole(Guid Id, [FromBody] string assignRole)
        {
            var user = await _userManager.FindByIdAsync(Id.ToString());
            if (user == null)
                return NotFound(Result<bool>.Failure("Không tìm thấy tài khoản."));

            return await PerformRoleAssignmentAsync(user, assignRole);
        }

        private async Task<ActionResult> PerformRoleAssignmentAsync(AppUser user, string targetRoleName)
        {
            var targetRole = await _roleManager.FindByNameAsync(targetRoleName);
            if (targetRole == null || string.IsNullOrWhiteSpace(targetRole.Name))
                return NotFound(Result<bool>.Failure("Không tìm thấy vai trò đích."));

            var currentRoles = await _userManager.GetRolesAsync(user);
            if (currentRoles.Count > 0)
            {
                var removeRes = await _userManager.RemoveFromRolesAsync(user, currentRoles);
                if (!removeRes.Succeeded)
                    return BadRequest(Result<bool>.Failure(string.Join(", ", removeRes.Errors.Select(e => e.Description))));
            }

            var addRes = await _userManager.AddToRoleAsync(user, targetRole.Name);
            if (!addRes.Succeeded)
                return BadRequest(Result<bool>.Failure(string.Join(", ", addRes.Errors.Select(e => e.Description))));

            user.Role = targetRole.Name;
            await _userManager.UpdateAsync(user);

            return Ok(Result<bool>.Success(true));
        }

        [Authorize(Roles = RoleConstants.AdminOrHR)]
        [HttpPost("assign-claim")]
        public async Task<ActionResult> AssignClaim([FromBody] AssignClaimDto dto)
        {
            var user = await _userManager.FindByEmailAsync(dto.Email);
            if (user == null)
                return NotFound(Result<bool>.Failure("Không tìm thấy tài khoản."));

            var claims = await _userManager.GetClaimsAsync(user);
            if (claims.Any(c => c.Type == "permission" && c.Value == dto.ClaimValue))
                return BadRequest(Result<bool>.Failure("Tài khoản đã sở hữu quyền này."));

            var result = await _userManager.AddClaimAsync(user, new Claim("permission", dto.ClaimValue));
            if (!result.Succeeded)
                return BadRequest(Result<bool>.Failure(string.Join(", ", result.Errors.Select(e => e.Description))));

            return Ok(Result<bool>.Success(true));
        }
    }
}
