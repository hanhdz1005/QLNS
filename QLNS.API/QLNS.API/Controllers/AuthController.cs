using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using QLNS.Core.Common;
using QLNS.Core.Dto;
using QLNS.Core.Interfaces;
using QLNSCore.Entities;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Claims;
using System.Threading.Tasks;

namespace QLNS.API.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class AuthController : ControllerBase
    {
        private readonly IAuthRepository _authRepository;
        private readonly UserManager<AppUser> _userManager;
        private readonly RoleManager<AppRole> _roleManager;
        private readonly IEmployeeRepository _employeeRepository;

        public AuthController(
            IAuthRepository authRepository,
            UserManager<AppUser> userManager,
            RoleManager<AppRole> roleManager,
            IEmployeeRepository employeeRepository)
        {
            _authRepository = authRepository;
            _userManager = userManager;
            _roleManager = roleManager;
            _employeeRepository = employeeRepository;
        }

        private async Task<bool> CheckEmail(string email)
        {
            var user = await _userManager.FindByEmailAsync(email);
            return user == null;
        }

        [HttpPost("register")]
        public async Task<ActionResult> Register(RegisterDto dto)
        {
            var isCheckEmail = await CheckEmail(dto.Email);
            if (!isCheckEmail) return BadRequest(Result<bool>.Failure("Email is already in use"));

            try
            {
                var data = await _authRepository.RegisterAsync(dto.DisplayName, dto.UserName, dto.Email, dto.Password);
                return Ok(Result<TokenDto>.Success(data));
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(Result<bool>.Failure(ex.Message));
            }
        }

        [HttpPost("login")]
        public async Task<ActionResult> Login(LoginDto dto)
        {
            try
            {
                var data = await _authRepository.LoginAsync(dto.Email, dto.Password);
                return Ok(Result<TokenDto>.Success(data));
            }
            catch (KeyNotFoundException ex)
            {
                return NotFound(Result<string>.Failure(ex.Message));
            }
            catch (Exception ex)
            {
                return BadRequest(Result<string>.Failure(ex.Message));
            }
        }

        [HttpPost("refresh")]
        public async Task<ActionResult> RefreshToken([FromBody] RefreshTokenDto dto)
        {
            try
            {
                var data = await _authRepository.RefreshTokenAsync(dto.AccessToken, dto.RefreshToken);
                return Ok(Result<AuthResultDto>.Success(data));
            }
            catch (KeyNotFoundException ex)
            {
                return NotFound(Result<string>.Failure(ex.Message));
            }
        }

        [HttpGet("getCurrentUser")]
        public async Task<IActionResult> GetCurrentUser()
        {
            var email = User.FindFirstValue(ClaimTypes.Email);
            if (email == null)
                return Unauthorized(Result<bool>.Failure("Không xác định được danh tính người dùng.", errorCode: "UNAUTHORIZED"));

            var user = await _userManager.FindByEmailAsync(email);
            if (user == null)
                return Unauthorized(Result<bool>.Failure("Người dùng không tồn tại.", errorCode: "USER_NOT_FOUND"));

            var employee = await _employeeRepository.GetByIdentifierAsync(email);
            bool hasRegisteredFace = !string.IsNullOrWhiteSpace(user.FaceEmbedding)
                || !string.IsNullOrWhiteSpace(employee?.FaceEmbedding);

            var rawRole = string.IsNullOrWhiteSpace(user.Role) ? RoleConstants.Employee : user.Role.Trim();
            var appRole = await _roleManager.FindByNameAsync(rawRole);
            var roleName = appRole?.Name ?? QLNS.Infrastructure.Data.Config.IdentitySeed.NormalizeRoleName(rawRole);
            var roleBranch = appRole != null && !string.IsNullOrWhiteSpace(appRole.Branch)
                ? appRole.Branch
                : QLNS.Infrastructure.Data.Config.IdentitySeed.ResolveDefaultBranch(roleName);
            var roleDisplayName = !string.IsNullOrWhiteSpace(appRole?.DisplayName)
                ? appRole.DisplayName
                : roleName;

            var data = new GetCurrentUserDto
            {
                Id = Guid.Parse(user.Id),
                Email = user.Email ?? email,
                DisplayName = user.DisplayName,
                Role = roleName,
                RoleBranch = roleBranch,
                RoleDisplayName = roleDisplayName,
                HasRegisteredFace = hasRegisteredFace,
                MustChangePassword = user.MustChangePassword,
                FaceImageUrl = user.AvatarUrl ?? employee?.FaceImageUrl
            };

            return Ok(Result<GetCurrentUserDto>.Success(data));
        }

        [Authorize]
        [HttpPost("change-password")]
        public async Task<IActionResult> ChangePassword([FromBody] ChangePasswordDto dto)
        {
            var email = User.FindFirstValue(ClaimTypes.Email);
            if (string.IsNullOrWhiteSpace(email))
                return Unauthorized(Result<string>.Failure("Không xác định được tài khoản đang đăng nhập."));

            if (string.IsNullOrWhiteSpace(dto.NewPassword) || dto.NewPassword != dto.ConfirmPassword)
                return BadRequest(Result<string>.Failure("Mật khẩu mới và xác nhận mật khẩu không khớp."));

            if (dto.CurrentPassword == dto.NewPassword)
                return BadRequest(Result<string>.Failure("Mật khẩu mới phải khác mật khẩu hiện tại."));

            var user = await _userManager.FindByEmailAsync(email);
            if (user == null)
                return NotFound(Result<string>.Failure("Không tìm thấy tài khoản người dùng."));

            var changeResult = await _userManager.ChangePasswordAsync(user, dto.CurrentPassword, dto.NewPassword);
            if (!changeResult.Succeeded)
            {
                var errMsg = string.Join("; ", changeResult.Errors.Select(e => e.Description));
                return BadRequest(Result<string>.Failure(errMsg));
            }

            user.MustChangePassword = false;
            await _userManager.UpdateAsync(user);

            return Ok(Result<bool>.Success(true, "Đổi mật khẩu thành công."));
        }
    }
}
