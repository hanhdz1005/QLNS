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
    public class EmployeeService : IEmployeeService
    {
        public const string DefaultNewUserPassword = "123456aA@";

        private readonly IUnitOfWork _uow;
        private readonly IMapper _mapper;
        private readonly UserManager<AppUser> _userManager;
        private readonly RoleManager<AppRole> _roleManager;

        public EmployeeService(
            IUnitOfWork uow,
            IMapper mapper,
            UserManager<AppUser> userManager,
            RoleManager<AppRole> roleManager)
        {
            _uow = uow;
            _mapper = mapper;
            _userManager = userManager;
            _roleManager = roleManager;
        }

        public async Task<IEnumerable<EmployeeDto>> GetAllAsync()
        {
            var employees = await _uow.EmployeeRepository
                .Query()
                .Include(e => e.Department)
                .Include(e => e.Position)
                .Include(e => e.WorkShift)
                .Include(e => e.Manager)
                .OrderBy(e => e.FullName)
                .ToListAsync();

            return _mapper.Map<IReadOnlyList<EmployeeDto>>(employees);
        }

        public async Task<PagedResult<EmployeeDto>> GetFilterAsync(int pageIndex, int pageSize, string? search)
        {
            var query = _uow.EmployeeRepository
                .Query()
                .Include(e => e.Department)
                .Include(e => e.Position)
                .Include(e => e.WorkShift)
                .Include(e => e.Manager)
                .AsQueryable();

            if (!string.IsNullOrWhiteSpace(search))
            {
                search = search.Trim().ToLower();
                query = query.Where(e =>
                    e.FullName.ToLower().Contains(search)
                    || e.Code.ToLower().Contains(search)
                    || e.Email.ToLower().Contains(search));
            }

            return await query
                .OrderBy(e => e.FullName)
                .ToPagedResultAsync<Employee, EmployeeDto>(pageIndex, pageSize, _mapper);
        }

        public async Task<EmployeeDto> GetByIdAsync(Guid id)
        {
            var item = await _uow.EmployeeRepository
                .Query()
                .Include(e => e.Department)
                .Include(e => e.Position)
                .Include(e => e.WorkShift)
                .Include(e => e.Manager)
                .FirstOrDefaultAsync(e => e.Id == id);

            if (item == null)
                throw new KeyNotFoundException("Not found employee");

            return _mapper.Map<EmployeeDto>(item);
        }

        public async Task<EmployeeDto> AddAsync(AddEmployeeDto dto)
        {
            var normalizedEmail = dto.Email.Trim();
            var emailExists = await _uow.EmployeeRepository.Query()
                .AnyAsync(e => e.Email.ToLower() == normalizedEmail.ToLower());
            if (emailExists)
                throw new InvalidOperationException($"Email '{normalizedEmail}' đã tồn tại trong danh sách nhân viên.");

            var department = await _uow.DepartmentRepository.GetAsync(dto.DepartmentId);
            if (department == null)
                throw new KeyNotFoundException("Department not found");

            var position = await _uow.PositionRepository.GetAsync(dto.PositionId);
            if (position == null)
                throw new KeyNotFoundException("Position not found");

            WorkShift? shift = null;
            if (dto.WorkShiftId.HasValue && dto.WorkShiftId.Value != Guid.Empty)
            {
                shift = await _uow.WorkShiftRepository.GetAsync(dto.WorkShiftId.Value);
                if (shift == null)
                    throw new KeyNotFoundException("Không tìm thấy ca làm việc đã chọn.");
            }
            else
            {
                shift = await _uow.WorkShiftRepository.Query()
                    .OrderByDescending(s => s.IsDefault)
                    .FirstOrDefaultAsync();
            }

            var entity = _mapper.Map<Employee>(dto);
            entity.Id = Guid.NewGuid();
            entity.Email = normalizedEmail;
            entity.Address = dto.Address?.Trim() ?? string.Empty;
            entity.DepartmentName = department.DepartmentName;
            entity.PositionName = position.PositionName;
            entity.WorkShiftId = shift?.Id;
            entity.WorkShift = null;
            entity.CreateDate = DateTime.UtcNow;
            entity.UpdatedDate = DateTime.UtcNow;
            entity.Code = StringHelper.GenerateCode(dto.FullName);

            await _uow.EmployeeRepository.AddAsync(entity);

            // Tự động tạo tài khoản đăng nhập (Email + mật khẩu mặc định 123456aA@, bắt buộc đổi khi đăng nhập lần đầu)
            await EnsureEmployeeAccountAsync(entity);

            var result = _mapper.Map<EmployeeDto>(entity);
            if (shift != null)
            {
                result.WorkShiftName = shift.Name;
                result.WorkShiftStart = shift.StartTime;
                result.WorkShiftEnd = shift.EndTime;
            }
            return result;
        }

        private async Task EnsureEmployeeAccountAsync(Employee employee)
        {
            var existingUser = await _userManager.FindByEmailAsync(employee.Email);
            if (existingUser != null) return;

            if (!await _roleManager.RoleExistsAsync(RoleConstants.Employee))
            {
                await _roleManager.CreateAsync(new AppRole(RoleConstants.Employee)
                {
                    Branch = RoleConstants.BranchEmployee,
                    DisplayName = "Nhân viên",
                    IsSystemRequired = false
                });
            }

            var newUser = new AppUser
            {
                UserName = employee.Email,
                Email = employee.Email,
                DisplayName = employee.FullName,
                Code = employee.Code,
                Role = RoleConstants.Employee,
                MustChangePassword = true,
                EmailConfirmed = true
            };

            var createResult = await _userManager.CreateAsync(newUser, DefaultNewUserPassword);
            if (createResult.Succeeded)
            {
                await _userManager.AddToRoleAsync(newUser, RoleConstants.Employee);
            }
        }

        public async Task<EmployeeDto> UpdateAsync(Guid id, AddEmployeeDto dto)
        {
            var exist = await _uow.EmployeeRepository.GetAsync(id);
            if (exist == null)
                throw new KeyNotFoundException("Not found employee");

            var department = await _uow.DepartmentRepository.GetAsync(dto.DepartmentId);
            if (department == null)
                throw new KeyNotFoundException("Department not found");

            var position = await _uow.PositionRepository.GetAsync(dto.PositionId);
            if (position == null)
                throw new KeyNotFoundException("Position not found");

            WorkShift? shift = null;
            if (dto.WorkShiftId.HasValue && dto.WorkShiftId.Value != Guid.Empty)
            {
                shift = await _uow.WorkShiftRepository.GetAsync(dto.WorkShiftId.Value);
                if (shift == null)
                    throw new KeyNotFoundException("Không tìm thấy ca làm việc đã chọn.");
            }

            var entity = _mapper.Map<Employee>(dto);
            entity.Id = id;
            entity.Email = dto.Email.Trim();
            entity.Address = dto.Address?.Trim() ?? string.Empty;
            entity.DepartmentName = department.DepartmentName;
            entity.PositionName = position.PositionName;
            entity.WorkShiftId = shift?.Id ?? exist.WorkShiftId;
            entity.WorkShift = null;
            entity.CreateDate = exist.CreateDate;
            entity.UpdatedDate = DateTime.UtcNow;
            entity.Code = exist.Code;
            entity.FaceEmbedding = exist.FaceEmbedding;
            entity.FaceImageUrl = exist.FaceImageUrl;
            entity.FaceRegisteredAt = exist.FaceRegisteredAt;

            await _uow.EmployeeRepository.UpdateAsync(id, entity);
            var result = _mapper.Map<EmployeeDto>(entity);
            if (shift != null)
            {
                result.WorkShiftName = shift.Name;
                result.WorkShiftStart = shift.StartTime;
                result.WorkShiftEnd = shift.EndTime;
            }
            return result;
        }

        public async Task<bool> DeleteAsync(Guid id)
        {
            var exist = await _uow.EmployeeRepository.GetAsync(id);
            if (exist == null)
                throw new KeyNotFoundException("Not found employee");

            var normalizedEmail = (exist.Email ?? string.Empty).Trim();

            // Bảo vệ hồ sơ / tài khoản Quản trị viên (Admin) gốc
            if (string.Equals(normalizedEmail, "admin@gmail.com", StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException("Không thể xóa hồ sơ của tài khoản Quản trị viên (Admin).");

            var matchedUser = !string.IsNullOrWhiteSpace(normalizedEmail)
                ? (await _userManager.FindByEmailAsync(normalizedEmail)
                    ?? await _userManager.FindByNameAsync(normalizedEmail))
                : null;

            if (matchedUser != null && string.Equals(matchedUser.Role, RoleConstants.Admin, StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException("Không thể xóa nhân viên đang gắn với tài khoản Quản trị viên (Admin).");

            // Gỡ liên kết Trưởng phòng ban nếu nhân viên này đang phụ trách phòng ban nào đó
            var managedDepts = await _uow.DepartmentRepository.Query()
                .Where(d => d.ManagerEmployeeId == id)
                .ToListAsync();
            foreach (var dept in managedDepts)
            {
                dept.ManagerEmployeeId = null;
                await _uow.DepartmentRepository.UpdateAsync(dept.Id, dept);
            }

            // Gỡ liên kết quản lý trực tiếp của nhân viên cấp dưới (nếu có)
            var subordinates = await _uow.EmployeeRepository.Query()
                .Where(e => e.ManagerId == id)
                .ToListAsync();
            foreach (var sub in subordinates)
            {
                sub.ManagerId = null;
                await _uow.EmployeeRepository.UpdateAsync(sub.Id, sub);
            }

            // Xóa bản ghi nhân viên
            await _uow.EmployeeRepository.DeleteAsync(id);

            // Tự động xóa tài khoản đăng nhập tương ứng của nhân viên
            if (matchedUser != null)
            {
                await _userManager.DeleteAsync(matchedUser);
            }

            return true;
        }

        public async Task<EmployeeDto> GetProfileAsync(string userIdentifier)
        {
            var item = await _uow.EmployeeRepository.GetByIdentifierAsync(userIdentifier);
            if (item == null)
                throw new KeyNotFoundException("Không tìm thấy hồ sơ nhân viên");

            var full = await _uow.EmployeeRepository
                .Query()
                .Include(e => e.Department)
                .Include(e => e.Position)
                .Include(e => e.WorkShift)
                .Include(e => e.Manager)
                .FirstOrDefaultAsync(e => e.Id == item.Id);

            return _mapper.Map<EmployeeDto>(full ?? item);
        }
    }
}
