using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.Tokens;
using QLNS.Core.Common;
using QLNS.Core.Interfaces;
using QLNSCore.Entities;
using System;
using System.Collections.Generic;
using System.IdentityModel.Tokens.Jwt;
using System.Linq;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;

namespace QLNS.Infrastructure.Respository
{
    public class TokenRepository : ITokenRepository
    {
        private readonly IConfiguration _config;
        private readonly SymmetricSecurityKey _key;
        private readonly UserManager<AppUser> _userManager;
        private readonly RoleManager<AppRole> _roleManager;

        public TokenRepository(IConfiguration config, UserManager<AppUser> userManager, RoleManager<AppRole> roleManager)
        {
            _config = config;
            _roleManager = roleManager;
            _userManager = userManager;

            var key = _config["Jwt:Key"]
                ?? throw new InvalidOperationException("Jwt:Key is missing");
            _key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(key));
        }

        public string CreateToken(AppUser appUser)
        {
            var rawRole = string.IsNullOrWhiteSpace(appUser.Role)
                ? RoleConstants.Employee
                : appUser.Role.Trim();

            var appRole = _roleManager.FindByNameAsync(rawRole).GetAwaiter().GetResult();
            var roleName = appRole?.Name ?? QLNS.Infrastructure.Data.Config.IdentitySeed.NormalizeRoleName(rawRole);
            var branch = appRole != null && !string.IsNullOrWhiteSpace(appRole.Branch)
                ? appRole.Branch
                : QLNS.Infrastructure.Data.Config.IdentitySeed.ResolveDefaultBranch(roleName);

            var creds = new SigningCredentials(_key, SecurityAlgorithms.HmacSha256);
            var claims = new List<Claim>
            {
                new Claim(JwtRegisteredClaimNames.Email, appUser.Email ?? string.Empty),
                new Claim(JwtRegisteredClaimNames.PreferredUsername, appUser.UserName ?? string.Empty),
                new Claim(JwtRegisteredClaimNames.GivenName, appUser.DisplayName ?? string.Empty),
                new Claim(ClaimTypes.Role, roleName),
                new Claim("role_branch", branch),
                new Claim(ClaimTypes.NameIdentifier, appUser.Id)
            };

            // Kế thừa quyền theo nhánh cho Custom Roles (VD: Trưởng phòng IT -> kế thừa DepartmentManager)
            if (!string.Equals(roleName, branch, StringComparison.OrdinalIgnoreCase))
            {
                claims.Add(new Claim(ClaimTypes.Role, branch));
            }

            var tokenDescriptor = new SecurityTokenDescriptor
            {
                Subject = new ClaimsIdentity(claims),
                Expires = DateTime.Now.AddDays(10),
                Issuer = _config["Jwt:Issuer"],
                SigningCredentials = creds,
            };

            var tokenHandler = new JwtSecurityTokenHandler();
            return tokenHandler.WriteToken(tokenHandler.CreateToken(tokenDescriptor));
        }

        public string GenerateRefreshToken()
        {
            var randomBytes = new byte[64];
            using var rng = RandomNumberGenerator.Create();
            rng.GetBytes(randomBytes);
            return Convert.ToBase64String(randomBytes);
        }

        public ClaimsPrincipal GetPrincipalFromExpiredToken(string token)
        {
            var tokenValidationParameters = new TokenValidationParameters
            {
                ValidateAudience = false,
                ValidateIssuer = false,
                ValidateIssuerSigningKey = true,
                IssuerSigningKey = new SymmetricSecurityKey(
                    Encoding.UTF8.GetBytes(_config["Jwt:Key"]!)),
                ValidateLifetime = false
            };

            var tokenHandler = new JwtSecurityTokenHandler();
            return tokenHandler.ValidateToken(token, tokenValidationParameters, out _);
        }
    }
}
