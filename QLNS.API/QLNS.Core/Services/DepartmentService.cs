using AutoMapper;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using QLNS.Core.Common;
using QLNS.Core.Dto;
using QLNS.Core.Interfaces;
using QLNS.Core.Interfaces.IService;
using QLNSCore.Entities;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace QLNS.Core.Services
{
    public class DepartmentService : IDepartmentService
    {
        private readonly IUnitOfWork _uow;
        private readonly IMapper _mapper;
        private readonly UserManager<AppUser> _userManager;

        public DepartmentService(
            IUnitOfWork uow,
            IMapper mapper,
            UserManager<AppUser> userManager)
        {
            _uow = uow;
            _mapper = mapper;
            _userManager = userManager;
        }

        private async Task<List<DepartmentDto>> EnrichDepartmentsAsync(List<Department> departments)
        {
            if (departments.Count == 0) return new List<DepartmentDto>();

            var empIds = departments
                .Where(d => d.ManagerEmployeeId.HasValue)
                .Select(d => d.ManagerEmployeeId!.Value)
                .Distinct()
                .ToList();

            var empNames = empIds.Count > 0
                ? await _uow.EmployeeRepository.Query()
                    .Where(e => empIds.Contains(e.Id))
                    .ToDictionaryAsync(e => e.Id, e => e.FullName)
                : new Dictionary<Guid, string>();

            var deptIds = departments.Select(d => d.Id).ToList();
            var empCounts = await _uow.EmployeeRepository.Query()
                .Where(e => deptIds.Contains(e.DepartmentId))
                .GroupBy(e => e.DepartmentId)
                .Select(g => new { DeptId = g.Key, Count = g.Count() })
                .ToDictionaryAsync(x => x.DeptId, x => x.Count);

            return departments.Select(d => new DepartmentDto
            {
                Id = d.Id,
                DepartmentName = d.DepartmentName,
                Code = d.Code,
                Description = d.Description,
                CreateDate = d.CreateDate,
                ManagerEmployeeId = d.ManagerEmployeeId,
                ManagerEmployeeName = d.ManagerEmployeeId.HasValue && empNames.TryGetValue(d.ManagerEmployeeId.Value, out var mName)
                    ? mName
                    : null,
                EmployeeCount = empCounts.TryGetValue(d.Id, out var c) ? c : 0
            }).ToList();
        }

        public async Task<IEnumerable<DepartmentDto>> GetAllAsync()
        {
            var departments = await _uow.DepartmentRepository
                .Query()
                .OrderBy(d => d.DepartmentName)
                .ToListAsync();

            return await EnrichDepartmentsAsync(departments);
        }

        public async Task<PagedResult<DepartmentDto>> GetFilterAsync(int pageIndex, int pageSize, string? search)
        {
            var query = _uow.DepartmentRepository.Query();

            if (!string.IsNullOrWhiteSpace(search))
            {
                search = search.Trim().ToLower();
                query = query.Where(d => d.DepartmentName.ToLower().Contains(search));
            }

            var totalCount = await query.CountAsync();
            var totalPages = (int)Math.Ceiling(totalCount / (double)pageSize);
            var items = await query
                .OrderBy(d => d.DepartmentName)
                .Skip((pageIndex - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();

            var dtos = await EnrichDepartmentsAsync(items);
            return new PagedResult<DepartmentDto>
            {
                Items = dtos,
                PageIndex = pageIndex,
                PageSize = pageSize,
                TotalCount = totalCount,
                TotalPages = totalPages
            };
        }

        public async Task<DepartmentDto> GetByIdAsync(Guid id)
        {
            var department = await _uow.DepartmentRepository.GetAsync(id);
            if (department == null)
                throw new KeyNotFoundException("Not found department");

            return (await EnrichDepartmentsAsync(new List<Department> { department })).First();
        }

        private async Task ValidateAndSyncManagerAsync(AddDepartmentDto dto)
        {
            var hasAnyEmployees = await _uow.EmployeeRepository.Query().AnyAsync();
            if (hasAnyEmployees && !dto.ManagerEmployeeId.HasValue)
            {
                throw new InvalidOperationException("Mỗi phòng ban bắt buộc phải chọn 1 Trưởng phòng ban.");
            }

            if (dto.ManagerEmployeeId.HasValue)
            {
                var managerEmp = await _uow.EmployeeRepository.GetAsync(dto.ManagerEmployeeId.Value);
                if (managerEmp == null)
                    throw new KeyNotFoundException("Không tìm thấy nhân viên làm Trưởng phòng ban.");

                // Tự động nâng quyền sang DepartmentManager nếu đang là Employee thường
                var user = await _userManager.FindByEmailAsync(managerEmp.Email);
                if (user != null && string.Equals(user.Role, RoleConstants.Employee, StringComparison.OrdinalIgnoreCase))
                {
                    var currentRoles = await _userManager.GetRolesAsync(user);
                    if (currentRoles.Count > 0)
                        await _userManager.RemoveFromRolesAsync(user, currentRoles);
                    await _userManager.AddToRoleAsync(user, RoleConstants.DepartmentManager);
                    user.Role = RoleConstants.DepartmentManager;
                    await _userManager.UpdateAsync(user);
                }
            }
        }

        public async Task<DepartmentDto> AddAsync(AddDepartmentDto department)
        {
            var exist = await _uow.DepartmentRepository
                .CheckAsync(d => d.DepartmentName.Trim().ToLower() == department.DepartmentName.Trim().ToLower());
            if (exist)
                throw new InvalidOperationException("Department already exist");

            await ValidateAndSyncManagerAsync(department);

            var entity = new Department
            {
                Id = Guid.NewGuid(),
                DepartmentName = department.DepartmentName.Trim(),
                Description = department.Description?.Trim() ?? string.Empty,
                Code = StringHelper.GenerateCode(department.DepartmentName),
                CreateDate = DateTime.UtcNow,
                ManagerEmployeeId = department.ManagerEmployeeId
            };

            await _uow.DepartmentRepository.AddAsync(entity);
            return (await EnrichDepartmentsAsync(new List<Department> { entity })).First();
        }

        public async Task<DepartmentDto> UpdateAsync(Guid id, AddDepartmentDto department)
        {
            var exist = await _uow.DepartmentRepository.GetAsync(id);
            if (exist == null)
                throw new KeyNotFoundException("Not found department");

            await ValidateAndSyncManagerAsync(department);

            exist.DepartmentName = department.DepartmentName.Trim();
            exist.Description = department.Description?.Trim() ?? string.Empty;
            exist.ManagerEmployeeId = department.ManagerEmployeeId;

            await _uow.DepartmentRepository.UpdateAsync(id, exist);
            return (await EnrichDepartmentsAsync(new List<Department> { exist })).First();
        }

        public async Task<bool> DeleteAsync(Guid id)
        {
            var exist = await _uow.DepartmentRepository.GetAsync(id);
            if (exist == null)
                throw new KeyNotFoundException("Not found department");

            await _uow.DepartmentRepository.DeleteAsync(id);
            return true;
        }
    }
}
