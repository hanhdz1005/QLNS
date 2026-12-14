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
    public class LeaveApprovalService : ILeaveApprovalService
    {
        private readonly IUnitOfWork _uow;
        private readonly IMapper _mapper;
        private readonly ICompanySettingService _settingService;
        private readonly UserManager<AppUser> _userManager;
        private readonly RoleManager<AppRole> _roleManager;

        public LeaveApprovalService(
            IUnitOfWork uow,
            IMapper mapper,
            ICompanySettingService settingService,
            UserManager<AppUser> userManager,
            RoleManager<AppRole> roleManager)
        {
            _uow = uow;
            _mapper = mapper;
            _settingService = settingService;
            _userManager = userManager;
            _roleManager = roleManager;
        }

        private static decimal CountWorkingLeaveDays(DateOnly from, DateOnly to)
        {
            decimal days = 0m;
            for (var d = from; d <= to; d = d.AddDays(1))
            {
                if (d.DayOfWeek != DayOfWeek.Sunday)
                    days += 1m;
            }
            return days > 0 ? days : 1m;
        }

        private async Task<HashSet<string>> GetDepartmentManagerEmailsAsync()
        {
            var deptManagerRoleNames = (await _roleManager.Roles
                .Where(r => r.Branch == RoleConstants.BranchDepartmentManager || r.Name == RoleConstants.DepartmentManager)
                .Select(r => r.Name)
                .ToListAsync())
                .Where(n => !string.IsNullOrWhiteSpace(n))
                .Select(n => n!.Trim().ToLowerInvariant())
                .ToHashSet();

            deptManagerRoleNames.Add(RoleConstants.DepartmentManager.ToLowerInvariant());

            var users = await _userManager.Users
                .Select(u => new { u.Email, u.Role })
                .ToListAsync();

            return users
                .Where(u => !string.IsNullOrWhiteSpace(u.Email)
                    && !string.IsNullOrWhiteSpace(u.Role)
                    && deptManagerRoleNames.Contains(u.Role.Trim().ToLowerInvariant()))
                .Select(u => u.Email!.Trim().ToLowerInvariant())
                .ToHashSet();
        }

        private async Task EnsureApproverAuthorizedAsync(
            LeaveRequest entity,
            string? approverIdentifier,
            bool isAdmin,
            bool isHR)
        {
            if (isAdmin)
                return;

            var applicant = await _uow.EmployeeRepository
                .Query()
                .Include(e => e.Department)
                .FirstOrDefaultAsync(e => e.Id == entity.EmployeeId);

            if (applicant == null)
                return;

            Employee? approverEmp = null;
            if (!string.IsNullOrWhiteSpace(approverIdentifier))
            {
                approverEmp = await _uow.EmployeeRepository.GetByIdentifierAsync(approverIdentifier);
            }

            if (approverEmp != null && approverEmp.Id == applicant.Id)
            {
                throw new InvalidOperationException("Bạn không thể tự phê duyệt đơn nghỉ phép của chính mình.");
            }

            // Vai trò HR: KHÔNG được duyệt đơn của nhân viên thường, CHỈ được duyệt đơn của Trưởng phòng ban
            if (isHR)
            {
                var deptManagerEmails = await GetDepartmentManagerEmailsAsync();
                var applicantEmail = (applicant.Email ?? string.Empty).Trim().ToLowerInvariant();
                if (!deptManagerEmails.Contains(applicantEmail))
                {
                    throw new InvalidOperationException(
                        "Vai trò HR không được phép duyệt đơn nghỉ phép của nhân viên; chỉ được duyệt đơn của Trưởng phòng ban.");
                }
                return;
            }

            // Trưởng phòng ban: chỉ duyệt đơn của nhân viên thuộc phòng ban mình quản lý
            var dept = applicant.Department;
            if (dept == null || !dept.ManagerEmployeeId.HasValue || approverEmp == null || approverEmp.Id != dept.ManagerEmployeeId.Value)
            {
                var deptName = dept?.DepartmentName ?? "này";
                throw new InvalidOperationException(
                    $"Đơn nghỉ phép của nhân viên thuộc phòng ban '{deptName}' phải do Trưởng phòng ban đó phê duyệt!");
            }
        }

        public async Task<LeaveRequestDto> ApproveAsync(
            Guid id,
            string approvedBy,
            string? approverIdentifier = null,
            bool isAdmin = false,
            bool isHR = false)
        {
            var entity = await _uow.LeaveRequestRepository.GetAsync(id);
            if (entity == null)
                throw new KeyNotFoundException("Leave request not found");

            if (entity.Status != LeaveStatus.Pending)
                throw new InvalidOperationException("Only pending requests can be approved");

            await EnsureApproverAuthorizedAsync(entity, approverIdentifier, isAdmin, isHR);

            entity.Status = LeaveStatus.Approved;
            entity.AprovedBy = approvedBy;
            await _uow.LeaveRequestRepository.UpdateAsync(id, entity);

            var setting = await _settingService.GetRawSettingsAsync();
            var days = CountWorkingLeaveDays(entity.FromDate, entity.ToDate);

            // 1. Nếu nghỉ phép có lương -> trừ quỹ phép & ghi nhận vào Thưởng & Phạt (0đ)
            if (entity.LeaveType == LeaveType.AnnualLeave)
            {
                var year = entity.FromDate.Year;
                var defaultAnnualDays = Math.Round(setting.MonthlyPaidLeaveDays * 12m, 2);
                var balance = await _uow.LeaveBalanceRepository.GetByEmployeeAndYearAsync(entity.EmployeeId, year);
                if (balance == null)
                {
                    var employee = await _uow.EmployeeRepository.GetAsync(entity.EmployeeId);
                    balance = new LeaveBalance
                    {
                        Id = Guid.NewGuid(),
                        EmployeeId = entity.EmployeeId,
                        EmployeeName = employee?.FullName ?? entity.EmployeeName,
                        Year = year,
                        TotalLeaveDays = defaultAnnualDays,
                        UsedLeaveDays = days,
                        RemainingLeaveDays = Math.Max(0m, defaultAnnualDays - days)
                    };
                    await _uow.LeaveBalanceRepository.AddAsync(balance);
                }
                else
                {
                    balance.UsedLeaveDays += days;
                    balance.RemainingLeaveDays = Math.Max(0m, balance.TotalLeaveDays - balance.UsedLeaveDays);
                    await _uow.LeaveBalanceRepository.UpdateAsync(balance.Id, balance);
                }

                await _uow.BonusPenaltyRepository.AddAsync(new BonusPenalty
                {
                    Id = Guid.NewGuid(),
                    EmployeeId = entity.EmployeeId,
                    EmployeeName = entity.EmployeeName,
                    Type = BonusPenaltyType.Penalty,
                    Amount = 0m,
                    Reason = $"Nghỉ phép có lương ({days:0.##} ngày: {entity.FromDate:dd/MM/yyyy} - {entity.ToDate:dd/MM/yyyy}) - Đã duyệt (Không khấu trừ)",
                    Date = entity.FromDate,
                    Month = entity.FromDate.Month,
                    Year = entity.FromDate.Year
                });
            }
            // 2. Nếu nghỉ phép không lương -> tự động tạo bản ghi phạt theo mức phạt custom trong Setting
            else if (entity.LeaveType == LeaveType.UnpaidLeave)
            {
                var penaltyAmount = Math.Round(days * setting.UnpaidLeavePenaltyAmount, 0);
                await _uow.BonusPenaltyRepository.AddAsync(new BonusPenalty
                {
                    Id = Guid.NewGuid(),
                    EmployeeId = entity.EmployeeId,
                    EmployeeName = entity.EmployeeName,
                    Type = BonusPenaltyType.Penalty,
                    Amount = penaltyAmount,
                    Reason = $"Nghỉ phép không lương ({days:0.##} ngày: {entity.FromDate:dd/MM/yyyy} - {entity.ToDate:dd/MM/yyyy}) - {entity.Reason}",
                    Date = entity.FromDate,
                    Month = entity.FromDate.Month,
                    Year = entity.FromDate.Year
                });
            }

            return _mapper.Map<LeaveRequestDto>(entity);
        }

        public async Task<LeaveRequestDto> RejectAsync(
            Guid id,
            string rejectedBy,
            string? approverIdentifier = null,
            bool isAdmin = false,
            bool isHR = false)
        {
            var entity = await _uow.LeaveRequestRepository.GetAsync(id);
            if (entity == null)
                throw new KeyNotFoundException("Leave request not found");

            if (entity.Status != LeaveStatus.Pending)
                throw new InvalidOperationException("Only pending requests can be rejected");

            await EnsureApproverAuthorizedAsync(entity, approverIdentifier, isAdmin, isHR);

            entity.Status = LeaveStatus.Rejected;
            entity.AprovedBy = rejectedBy;
            await _uow.LeaveRequestRepository.UpdateAsync(id, entity);
            return _mapper.Map<LeaveRequestDto>(entity);
        }

        public async Task<PagedResult<LeaveRequestDto>> GetPendingApprovalsAsync(
            int pageIndex,
            int pageSize,
            string? approverIdentifier = null,
            bool isAdmin = false,
            bool isHR = false)
        {
            var query = _uow.LeaveRequestRepository.Query()
                .Include(l => l.Employee)
                .ThenInclude(e => e.Department)
                .Where(l => l.Status == LeaveStatus.Pending);

            if (!isAdmin)
            {
                var approverEmp = !string.IsNullOrWhiteSpace(approverIdentifier)
                    ? await _uow.EmployeeRepository.GetByIdentifierAsync(approverIdentifier)
                    : null;

                if (isHR)
                {
                    var deptManagerEmails = await GetDepartmentManagerEmailsAsync();
                    var approverId = approverEmp?.Id;
                    query = query.Where(l =>
                        l.Employee != null
                        && (!approverId.HasValue || l.EmployeeId != approverId.Value)
                        && deptManagerEmails.Contains(l.Employee.Email.ToLower()));
                }
                else if (approverEmp == null)
                {
                    query = query.Where(_ => false);
                }
                else
                {
                    var managedDeptIds = await _uow.DepartmentRepository.Query()
                        .Where(d => d.ManagerEmployeeId == approverEmp.Id)
                        .Select(d => d.Id)
                        .ToListAsync();

                    query = query.Where(l =>
                        l.Employee != null
                        && managedDeptIds.Contains(l.Employee.DepartmentId)
                        && l.EmployeeId != approverEmp.Id);
                }
            }

            return await query
                .OrderByDescending(l => l.CreatedDate)
                .ToPagedResultAsync<LeaveRequest, LeaveRequestDto>(pageIndex, pageSize, _mapper);
        }
    }
}
