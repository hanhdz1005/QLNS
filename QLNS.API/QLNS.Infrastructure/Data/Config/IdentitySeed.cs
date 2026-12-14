using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using QLNS.Core.Common;
using QLNSCore.Entities;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Claims;
using System.Threading.Tasks;

namespace QLNS.Infrastructure.Data.Config
{
    public class IdentitySeed
    {
        public static async Task EnsureExtendedSchemaAsync(AppDbContext dbContext)
        {
            const string roleSchemaSql = @"
IF COL_LENGTH('AspNetRoles', 'Branch') IS NULL
BEGIN
    ALTER TABLE [AspNetRoles] ADD [Branch] nvarchar(50) NOT NULL CONSTRAINT [DF_AspNetRoles_Branch] DEFAULT N'Employee';
END

IF COL_LENGTH('AspNetRoles', 'DisplayName') IS NULL
BEGIN
    ALTER TABLE [AspNetRoles] ADD [DisplayName] nvarchar(200) NOT NULL CONSTRAINT [DF_AspNetRoles_DisplayName] DEFAULT N'';
END

IF COL_LENGTH('AspNetRoles', 'Description') IS NULL
BEGIN
    ALTER TABLE [AspNetRoles] ADD [Description] nvarchar(500) NULL;
END

IF COL_LENGTH('AspNetRoles', 'IsSystemRequired') IS NULL
BEGIN
    ALTER TABLE [AspNetRoles] ADD [IsSystemRequired] bit NOT NULL CONSTRAINT [DF_AspNetRoles_IsSystemRequired] DEFAULT 0;
END
";

            const string extendedSchemaSql = @"
IF COL_LENGTH('ATTENDANCES', 'RegularHours') IS NULL
BEGIN
    ALTER TABLE [ATTENDANCES] ADD [RegularHours] decimal(5,2) NULL DEFAULT 0;
END

IF COL_LENGTH('ATTENDANCES', 'OvertimeHours') IS NULL
BEGIN
    ALTER TABLE [ATTENDANCES] ADD [OvertimeHours] decimal(5,2) NULL DEFAULT 0;
END

IF COL_LENGTH('ATTENDANCES', 'ScanCount') IS NULL
BEGIN
    ALTER TABLE [ATTENDANCES] ADD [ScanCount] int NOT NULL DEFAULT 1;
END

IF OBJECT_ID('OVERTIME_REQUESTS', 'U') IS NULL
BEGIN
    CREATE TABLE [OVERTIME_REQUESTS] (
        [Id] uniqueidentifier NOT NULL PRIMARY KEY,
        [EmployeeId] uniqueidentifier NOT NULL,
        [EmployeeName] nvarchar(200) NOT NULL,
        [Date] date NOT NULL,
        [StartTime] time NULL,
        [EndTime] time NULL,
        [RegisteredHours] decimal(5,2) NOT NULL,
        [OtType] int NOT NULL DEFAULT 1,
        [Multiplier] decimal(5,2) NOT NULL DEFAULT 1.00,
        [CompensationType] int NOT NULL DEFAULT 1,
        [Reason] nvarchar(500) NOT NULL,
        [Status] int NOT NULL,
        [ApprovedBy] nvarchar(200) NULL,
        [ApproverNote] nvarchar(500) NULL,
        [CreatedDate] date NOT NULL,
        CONSTRAINT [FK_OVERTIME_REQUESTS_EMPLOYEES_EmployeeId] FOREIGN KEY ([EmployeeId]) REFERENCES [EMPLOYEES] ([Id]) ON DELETE CASCADE
    );
    CREATE INDEX [IX_OVERTIME_REQUESTS_EmployeeId_Date] ON [OVERTIME_REQUESTS] ([EmployeeId], [Date]);
END

IF COL_LENGTH('OVERTIME_REQUESTS', 'StartTime') IS NULL
BEGIN
    ALTER TABLE [OVERTIME_REQUESTS] ADD [StartTime] time NULL;
END

IF COL_LENGTH('OVERTIME_REQUESTS', 'EndTime') IS NULL
BEGIN
    ALTER TABLE [OVERTIME_REQUESTS] ADD [EndTime] time NULL;
END

IF COL_LENGTH('OVERTIME_REQUESTS', 'OtType') IS NULL
BEGIN
    ALTER TABLE [OVERTIME_REQUESTS] ADD [OtType] int NOT NULL DEFAULT 1;
END

IF COL_LENGTH('OVERTIME_REQUESTS', 'Multiplier') IS NULL
BEGIN
    ALTER TABLE [OVERTIME_REQUESTS] ADD [Multiplier] decimal(5,2) NOT NULL DEFAULT 1.00;
END

IF COL_LENGTH('OVERTIME_REQUESTS', 'CompensationType') IS NULL
BEGIN
    ALTER TABLE [OVERTIME_REQUESTS] ADD [CompensationType] int NOT NULL DEFAULT 1;
END

IF COL_LENGTH('OVERTIME_REQUESTS', 'ApproverNote') IS NULL
BEGIN
    ALTER TABLE [OVERTIME_REQUESTS] ADD [ApproverNote] nvarchar(500) NULL;
END
";

            const string widenMultiplierSql = @"
DECLARE @ConstraintName nvarchar(200);
SELECT @ConstraintName = dc.name
FROM sys.default_constraints dc
JOIN sys.columns c ON dc.parent_object_id = c.object_id AND dc.parent_column_id = c.column_id
WHERE dc.parent_object_id = OBJECT_ID('OVERTIME_REQUESTS') AND c.name = 'Multiplier';

IF @ConstraintName IS NOT NULL
BEGIN
    EXEC('ALTER TABLE [OVERTIME_REQUESTS] DROP CONSTRAINT [' + @ConstraintName + ']');
END

ALTER TABLE [OVERTIME_REQUESTS] ALTER COLUMN [Multiplier] decimal(5,2) NOT NULL;
ALTER TABLE [OVERTIME_REQUESTS] ADD CONSTRAINT [DF_OVERTIME_REQUESTS_Multiplier] DEFAULT 1.00 FOR [Multiplier];
";

            const string policyAndShiftSchemaSql = @"
IF COL_LENGTH('AspNetUsers', 'MustChangePassword') IS NULL
BEGIN
    ALTER TABLE [AspNetUsers] ADD [MustChangePassword] bit NOT NULL CONSTRAINT [DF_AspNetUsers_MustChangePassword] DEFAULT 0;
END

IF COL_LENGTH('DEPARTMENTS', 'ManagerEmployeeId') IS NULL
BEGIN
    ALTER TABLE [DEPARTMENTS] ADD [ManagerEmployeeId] uniqueidentifier NULL;
END

IF OBJECT_ID('WORK_SHIFTS', 'U') IS NULL
BEGIN
    CREATE TABLE [WORK_SHIFTS] (
        [Id] uniqueidentifier NOT NULL PRIMARY KEY,
        [Name] nvarchar(120) NOT NULL,
        [StartTime] time NOT NULL,
        [EndTime] time NOT NULL,
        [BreakMinutes] int NOT NULL DEFAULT 60,
        [IsDefault] bit NOT NULL DEFAULT 0,
        [CreatedDate] datetime2 NOT NULL DEFAULT GETUTCDATE()
    );
END

IF COL_LENGTH('EMPLOYEES', 'WorkShiftId') IS NULL
BEGIN
    ALTER TABLE [EMPLOYEES] ADD [WorkShiftId] uniqueidentifier NULL;
END

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = 'FK_EMPLOYEES_WORK_SHIFTS_WorkShiftId')
BEGIN
    ALTER TABLE [EMPLOYEES] ADD CONSTRAINT [FK_EMPLOYEES_WORK_SHIFTS_WorkShiftId]
        FOREIGN KEY ([WorkShiftId]) REFERENCES [WORK_SHIFTS] ([Id]) ON DELETE SET NULL;
END

IF OBJECT_ID('COMPANY_SETTINGS', 'U') IS NULL
BEGIN
    CREATE TABLE [COMPANY_SETTINGS] (
        [Id] uniqueidentifier NOT NULL PRIMARY KEY,
        [DefaultOtMode] int NOT NULL DEFAULT 1,
        [AllowEmployeeChooseOtMode] bit NOT NULL DEFAULT 0,
        [AllowApproverOverrideOtMode] bit NOT NULL DEFAULT 1,
        [MaxMonthlyOtHours] decimal(5,2) NOT NULL DEFAULT 40.00,
        [HoursPerCompDay] decimal(5,2) NOT NULL DEFAULT 8.00,
        [WeekdayMultiplier] decimal(5,2) NOT NULL DEFAULT 1.00,
        [WeekendMultiplier] decimal(5,2) NOT NULL DEFAULT 1.50,
        [HolidayMultiplier] decimal(5,2) NOT NULL DEFAULT 2.00,
        [CustomOtRatesJson] nvarchar(500) NOT NULL DEFAULT N'[]',
        [MonthlyPaidLeaveDays] decimal(5,2) NOT NULL DEFAULT 1.00,
        [UnpaidLeavePenaltyAmount] decimal(18,2) NOT NULL DEFAULT 200000.00,
        [LateGraceMinutes] int NOT NULL DEFAULT 15,
        [UpdatedAt] datetime2 NOT NULL DEFAULT GETUTCDATE()
    );
END
";

            try { await dbContext.Database.ExecuteSqlRawAsync(roleSchemaSql); } catch { }
            try { await dbContext.Database.ExecuteSqlRawAsync(extendedSchemaSql); } catch { }
            try { await dbContext.Database.ExecuteSqlRawAsync(widenMultiplierSql); } catch { }
            try { await dbContext.Database.ExecuteSqlRawAsync(policyAndShiftSchemaSql); } catch { }

            // Seed default CompanySetting and default WorkShift if missing
            if (!await dbContext.CompanySetting.AnyAsync())
            {
                dbContext.CompanySetting.Add(new CompanySetting
                {
                    Id = Guid.NewGuid(),
                    DefaultOtMode = OvertimeCompensationType.CompensatoryLeave,
                    AllowEmployeeChooseOtMode = false,
                    AllowApproverOverrideOtMode = true,
                    MaxMonthlyOtHours = 40m,
                    HoursPerCompDay = 8m,
                    WeekdayMultiplier = 1.00m,
                    WeekendMultiplier = 1.50m,
                    HolidayMultiplier = 2.00m,
                    CustomOtRatesJson = "[]",
                    MonthlyPaidLeaveDays = 1.0m,
                    UnpaidLeavePenaltyAmount = 200000m,
                    LateGraceMinutes = 15,
                    UpdatedAt = DateTime.UtcNow
                });
                await dbContext.SaveChangesAsync();
            }

            if (!await dbContext.WorkShift.AnyAsync())
            {
                dbContext.WorkShift.Add(new WorkShift
                {
                    Id = Guid.NewGuid(),
                    Name = "Ca hành chính (08:30 - 17:30)",
                    StartTime = new TimeSpan(8, 30, 0),
                    EndTime = new TimeSpan(17, 30, 0),
                    BreakMinutes = 60,
                    IsDefault = true,
                    CreatedDate = DateTime.UtcNow
                });
                await dbContext.SaveChangesAsync();
            }
        }

        public static async Task SeedAdminAsync(UserManager<AppUser> userManager, RoleManager<AppRole> roleManager)
        {
            // 1. Seed 4 role mặc định cố định của hệ thống (Admin, HR, Trưởng phòng ban, Nhân viên)
            var defaultRoles = new List<(string Name, string Branch, string DisplayName, string Description, bool IsRequired)>
            {
                (RoleConstants.Admin, RoleConstants.BranchAdmin, "Quản trị viên (Admin)", "Toàn quyền quản trị hệ thống và cấu hình phân quyền", true),
                (RoleConstants.HR, RoleConstants.BranchHR, "HR", "Quản trị toàn diện nghiệp vụ nhân sự ngang quyền Admin (chỉ duyệt đơn nghỉ phép của Trưởng phòng ban)", true),
                (RoleConstants.DepartmentManager, RoleConstants.BranchDepartmentManager, "Trưởng phòng ban", "Xem và phê duyệt đơn nghỉ phép của nhân viên trong phòng ban mình quản lý", true),
                (RoleConstants.Employee, RoleConstants.BranchEmployee, "Nhân viên", "Nhân viên chấm công Face ID, nghỉ phép/OT và xem lương dự kiến cá nhân", true)
            };

            foreach (var r in defaultRoles)
            {
                var existing = await roleManager.FindByNameAsync(r.Name);
                if (existing == null)
                {
                    await roleManager.CreateAsync(new AppRole(r.Name)
                    {
                        Branch = r.Branch,
                        DisplayName = r.DisplayName,
                        Description = r.Description,
                        IsSystemRequired = r.IsRequired
                    });
                }
                else
                {
                    bool changed = false;
                    if (existing.Branch != r.Branch) { existing.Branch = r.Branch; changed = true; }
                    if (string.IsNullOrWhiteSpace(existing.DisplayName)) { existing.DisplayName = r.DisplayName; changed = true; }
                    if (string.IsNullOrWhiteSpace(existing.Description)) { existing.Description = r.Description; changed = true; }
                    if (existing.IsSystemRequired != r.IsRequired) { existing.IsSystemRequired = r.IsRequired; changed = true; }
                    if (changed)
                    {
                        await roleManager.UpdateAsync(existing);
                    }
                }
            }

            var validRoleNames = await roleManager.Roles
                .Where(r => r.Name != null)
                .Select(r => r.Name!)
                .ToListAsync();
            var legacyRoleNames = new[] { "User", "Leader", "Kế toán", "Accountant", "HRManager", "HRStaff" };

            // 2. Đồng bộ các tài khoản cũ (giữ nguyên custom roles hợp lệ, chuyển legacy role như Accountant -> Employee)
            var allUsers = await userManager.Users.ToListAsync();
            foreach (var u in allUsers)
            {
                var isLegacyOrMissing = string.IsNullOrWhiteSpace(u.Role)
                    || legacyRoleNames.Any(l => string.Equals(l, u.Role, StringComparison.OrdinalIgnoreCase))
                    || !validRoleNames.Any(v => string.Equals(v, u.Role, StringComparison.OrdinalIgnoreCase));

                var targetRole = isLegacyOrMissing ? NormalizeRoleName(u.Role) : u.Role.Trim();
                var currentRoles = await userManager.GetRolesAsync(u);

                if (u.Role != targetRole || !currentRoles.Contains(targetRole) || currentRoles.Count > 1)
                {
                    if (currentRoles.Count > 0)
                    {
                        await userManager.RemoveFromRolesAsync(u, currentRoles);
                    }
                    await userManager.AddToRoleAsync(u, targetRole);
                    u.Role = targetRole;
                    await userManager.UpdateAsync(u);
                }
            }

            // 3. Xóa hoàn toàn các role cũ không còn dùng (bao gồm Accountant)
            foreach (var legacyName in legacyRoleNames)
            {
                var legacyRole = await roleManager.FindByNameAsync(legacyName);
                if (legacyRole != null)
                {
                    await roleManager.DeleteAsync(legacyRole);
                }
            }

            // 4. Chỉ seed cứng duy nhất tài khoản Admin (theo yêu cầu hệ thống)
            await EnsureSeedUserAsync(
                userManager, "admin", "admin@gmail.com", "Administrator",
                "EMP001", RoleConstants.Admin, "Admin@1234", addAdminClaims: true);
        }

        public static string NormalizeRoleName(string? rawRole)
        {
            var lower = (rawRole ?? string.Empty).Trim().ToLowerInvariant();
            return lower switch
            {
                "admin" => RoleConstants.Admin,
                "hr" or "hrmanager" or "hr_manager" or "hr manager" or "hrstaff" or "hr_staff" or "hr staff" => RoleConstants.HR,
                "departmentmanager" or "department_manager" or "manager" or "leader" or "trưởng phòng" => RoleConstants.DepartmentManager,
                _ => RoleConstants.Employee
            };
        }

        public static string ResolveDefaultBranch(string? roleName)
        {
            var normalized = NormalizeRoleName(roleName);
            return normalized switch
            {
                RoleConstants.Admin => RoleConstants.BranchAdmin,
                RoleConstants.HR => RoleConstants.BranchHR,
                RoleConstants.DepartmentManager => RoleConstants.BranchDepartmentManager,
                _ => RoleConstants.BranchEmployee
            };
        }

        private static async Task EnsureSeedUserAsync(
            UserManager<AppUser> userManager,
            string userName,
            string email,
            string displayName,
            string code,
            string role,
            string password,
            bool addAdminClaims)
        {
            var existing = await userManager.FindByEmailAsync(email);
            if (existing != null)
            {
                if (string.IsNullOrWhiteSpace(existing.Code) || existing.Code == "ADMIN")
                {
                    existing.Code = code;
                    await userManager.UpdateAsync(existing);
                }
                return;
            }

            var newUser = new AppUser
            {
                UserName = userName,
                Email = email,
                DisplayName = displayName,
                Role = role,
                Code = code,
                EmailConfirmed = true
            };

            var createRes = await userManager.CreateAsync(newUser, password);
            if (!createRes.Succeeded)
            {
                return;
            }

            await userManager.AddToRoleAsync(newUser, role);

            if (addAdminClaims)
            {
                var claims = await userManager.GetClaimsAsync(newUser);
                if (!claims.Any(c => c.Type == "permission" && c.Value == "FULL.ACCESS"))
                {
                    await userManager.AddClaimAsync(newUser, new Claim("permission", "FULL.ACCESS"));
                }
                if (!claims.Any(c => c.Type == "permission" && c.Value == "ASSET.VIEW"))
                {
                    await userManager.AddClaimAsync(newUser, new Claim("permission", "ASSET.VIEW"));
                }
            }
        }
    }
}
