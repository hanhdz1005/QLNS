using Microsoft.AspNetCore.Identity;

namespace QLNSCore.Entities
{
    public class AppRole : IdentityRole
    {
        public AppRole() : base() { }

        public AppRole(string roleName) : base(roleName) { }

        /// <summary>
        /// Nhánh vai trò chính: Admin | DepartmentManager | Employee
        /// </summary>
        public string Branch { get; set; } = "Employee";

        /// <summary>
        /// Tên hiển thị thân thiện (VD: HR, Trưởng phòng IT, Nhân viên...)
        /// </summary>
        public string DisplayName { get; set; } = string.Empty;

        /// <summary>
        /// Mô tả phạm vi quyền của vai trò
        /// </summary>
        public string? Description { get; set; }

        /// <summary>
        /// Vai trò hệ thống bắt buộc (Admin, HR) - không được phép xóa
        /// </summary>
        public bool IsSystemRequired { get; set; } = false;
    }
}
