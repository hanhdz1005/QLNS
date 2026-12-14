namespace QLNS.Core.Common
{
    public static class RoleConstants
    {
        // 4 nhánh vai trò chính
        public const string BranchAdmin = "Admin";
        public const string BranchHR = "HR";
        public const string BranchDepartmentManager = "DepartmentManager";
        public const string BranchEmployee = "Employee";

        // Các tên Role hệ thống cốt lõi
        public const string Admin = "Admin";
        public const string HR = "HR";
        public const string DepartmentManager = "DepartmentManager";
        public const string Employee = "Employee";

        // Nhóm quyền tổng hợp theo 3 nhánh (Custom roles kế thừa claim nhánh cha trong JWT)
        public const string AdminOrHR = "Admin, HR";
        public const string ApproverRoles = "Admin, HR, DepartmentManager";
        public const string AttendanceViewAllRoles = "Admin, HR";
        public const string AllRoles = "Admin, HR, DepartmentManager, Employee";

        // 4 role mặc định của hệ thống tuyệt đối không thể chỉnh sửa hay xóa
        public static readonly string[] MandatoryRoles =
        {
            Admin,
            HR,
            DepartmentManager,
            Employee
        };

        // Các nhánh cho phép Admin & HR tùy biến thêm/sửa/xóa role mới
        public static readonly string[] CustomizableBranches =
        {
            BranchDepartmentManager,
            BranchEmployee
        };

        public static readonly string[] AllBranches =
        {
            BranchAdmin,
            BranchHR,
            BranchDepartmentManager,
            BranchEmployee
        };
    }
}
