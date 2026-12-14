using System;
using System.ComponentModel.DataAnnotations;

namespace QLNS.Core.Dto
{
    public class RoleItemDto
    {
        public string Id { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public string DisplayName { get; set; } = string.Empty;
        public string Branch { get; set; } = "Employee";
        public string? Description { get; set; }
        public bool IsSystemRequired { get; set; }
        public int UserCount { get; set; }
    }

    public class CreateRoleDto
    {
        [Required]
        public string Name { get; set; } = string.Empty;

        public string? DisplayName { get; set; }

        [Required]
        public string Branch { get; set; } = "Employee";

        public string? Description { get; set; }
    }

    public class UpdateRoleDto
    {
        [Required]
        public string DisplayName { get; set; } = string.Empty;

        public string? Description { get; set; }
    }

    public class AddRolesDto
    {
        public string Name { get; set; } = string.Empty;
        public string? DisplayName { get; set; }
        public string? Description { get; set; }
    }

    public class UserInfoDto
    {
        public string Id { get; set; } = string.Empty;
        public string UserName { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string DisplayName { get; set; } = string.Empty;
        public string Role { get; set; } = string.Empty;
        public string RoleDisplayName { get; set; } = string.Empty;
        public string RoleBranch { get; set; } = "Employee";
    }

    public class AssignRoleDto
    {
        public string Email { get; set; } = string.Empty;
        public string Role { get; set; } = string.Empty;
    }

    public class AssignClaimDto
    {
        public string Email { get; set; } = string.Empty;
        public string ClaimValue { get; set; } = string.Empty;
    }
}
