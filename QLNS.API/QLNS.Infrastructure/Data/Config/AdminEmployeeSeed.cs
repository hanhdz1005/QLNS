using Microsoft.EntityFrameworkCore;
using QLNSCore.Entities;
using System;
using System.Linq;
using System.Threading.Tasks;

namespace QLNS.Infrastructure.Data.Config
{
    public static class AdminEmployeeSeed
    {
        public static async Task EnsureAdminEmployeeAsync(AppDbContext dbContext)
        {
            await EnsureDefaultHrOrgDataAsync(dbContext);

            const string adminEmail = "admin@gmail.com";

            var existingEmp = await dbContext.Employee
                .FirstOrDefaultAsync(e => e.Email.ToLower() == adminEmail);
            if (existingEmp != null)
                return;

            var dept = await dbContext.Department
                .FirstOrDefaultAsync(d => d.Code == "BQT" || d.DepartmentName == "Ban Quản Trị")
                ?? await dbContext.Department.FirstOrDefaultAsync();
            if (dept == null)
            {
                dept = new Department
                {
                    Id = Guid.NewGuid(),
                    DepartmentName = "Ban Quản Trị",
                    Code = "BQT",
                    Description = "Phòng ban quản trị hệ thống mặc định",
                    CreateDate = DateTime.UtcNow
                };
                dbContext.Department.Add(dept);
                await dbContext.SaveChangesAsync();
            }

            var pos = await dbContext.Position
                .FirstOrDefaultAsync(p => p.PositionName == "Quản trị viên (Admin)")
                ?? await dbContext.Position.FirstOrDefaultAsync();
            if (pos == null)
            {
                pos = new Position
                {
                    Id = Guid.NewGuid(),
                    PositionName = "Quản trị viên (Admin)",
                    BaseSalary = 20000000m,
                    Description = "Chức vụ quản trị hệ thống mặc định"
                };
                dbContext.Position.Add(pos);
                await dbContext.SaveChangesAsync();
            }

            var defaultShift = await dbContext.WorkShift
                .OrderByDescending(s => s.IsDefault)
                .FirstOrDefaultAsync();

            var adminUser = await dbContext.Users
                .FirstOrDefaultAsync(u => u.Email != null && u.Email.ToLower() == adminEmail);

            var adminEmployee = new Employee
            {
                Id = Guid.NewGuid(),
                Code = "EMP001",
                FullName = adminUser?.DisplayName ?? "Administrator",
                DateOfBirth = new DateOnly(1995, 1, 1),
                Gender = Gender.Male,
                PhoneNumber = "0900000001",
                Email = adminEmail,
                Address = "Trụ sở chính",
                DepartmentId = dept.Id,
                DepartmentName = dept.DepartmentName,
                PositionId = pos.Id,
                PositionName = pos.PositionName,
                WorkShiftId = defaultShift?.Id,
                JoinDate = DateOnly.FromDateTime(DateTime.Today),
                Status = EmployeeStatus.Active,
                CreateDate = DateTime.UtcNow,
                UpdatedDate = DateTime.UtcNow,
                FaceEmbedding = adminUser?.FaceEmbedding,
                FaceImageUrl = adminUser?.AvatarUrl,
                FaceRegisteredAt = adminUser?.FaceRegisteredAt
            };

            dbContext.Employee.Add(adminEmployee);

            if (!dept.ManagerEmployeeId.HasValue)
            {
                dept.ManagerEmployeeId = adminEmployee.Id;
            }

            await dbContext.SaveChangesAsync();
        }

        private static async Task EnsureDefaultHrOrgDataAsync(AppDbContext dbContext)
        {
            var hasHrDept = await dbContext.Department.AnyAsync(d =>
                d.Code.ToUpper() == "HR"
                || d.DepartmentName.ToLower() == "phòng hr"
                || d.DepartmentName.ToLower() == "hr"
                || d.DepartmentName.ToLower() == "phòng nhân sự (hr)");

            if (!hasHrDept)
            {
                dbContext.Department.Add(new Department
                {
                    Id = Guid.NewGuid(),
                    DepartmentName = "Phòng HR",
                    Code = "HR",
                    Description = "Phòng ban Nhân sự (HR) mặc định",
                    CreateDate = DateTime.UtcNow
                });
            }

            var hasAdminPos = await dbContext.Position.AnyAsync(p =>
                p.PositionName.ToLower() == "quản trị viên (admin)" || p.PositionName.ToLower() == "admin");

            if (!hasAdminPos)
            {
                dbContext.Position.Add(new Position
                {
                    Id = Guid.NewGuid(),
                    PositionName = "Quản trị viên (Admin)",
                    BaseSalary = 20000000m,
                    Description = "Chức vụ quản trị hệ thống mặc định"
                });
            }

            var hasHrPos = await dbContext.Position.AnyAsync(p =>
                p.PositionName.ToLower() == "hr");

            if (!hasHrPos)
            {
                dbContext.Position.Add(new Position
                {
                    Id = Guid.NewGuid(),
                    PositionName = "HR",
                    BaseSalary = 15000000m,
                    Description = "Chức vụ Nhân sự (HR) mặc định"
                });
            }

            await dbContext.SaveChangesAsync();
        }
    }
}
