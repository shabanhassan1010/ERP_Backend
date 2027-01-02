#region
using ErpSystem.Application.Features.WorkDomains.DTOs;
using ErpSystem.Application.Interfaces.IRepository;
using ErpSystem.Domain.Enums;
using ErpSystem.Domain.Models.WorkDomains;
using ErpSystem.Infrastructure.DBContext;
using Microsoft.EntityFrameworkCore;
#endregion

namespace ErpSystem.Infrastructure.Repositories;

public class WorkDomainRepository : IWorkDomainRepository
{
    private readonly ErpSystemDbContext _context;

    public WorkDomainRepository(ErpSystemDbContext context)
    {
        _context = context;
    }

    #region To show
    public async Task<List<WorkDomainResponse>> GetAllAsync(int? onlyDepartmentId, CancellationToken cancellationToken)
    {
        return await _context.WorkDomains
            .Where(w => onlyDepartmentId == null || w.OwnerDepartmentId == onlyDepartmentId)
            .OrderBy(w => w.NameEn).ThenBy(w => w.WorkDomainId)
            .Select(w => new WorkDomainResponse
            {
                WorkDomainId = w.WorkDomainId,
                Code = w.Code,
                NameEn = w.NameEn,
                NameAr = w.NameAr,
                DepartmentId = w.OwnerDepartmentId,
                DepartmentName = w.OwnerDepartment.NameEn,
                CompanyId = w.CompanyId,
                CompanyName = w.Company.NameEn,
                IsActive = w.IsActive,
                TicketsEnabled = w.TicketsEnabled,
                TasksEnabled = w.TasksEnabled,
                ProjectsEnabled = w.ProjectsEnabled,
                EvaluationEnabled = w.EvaluationEnabled,
                AllowSelfClaim = w.AllowSelfClaim,
                RequireReassignReason = w.RequireReassignReason
            })
            .ToListAsync(cancellationToken);
    }

    public async Task<WorkDomainDetailsResponse?> GetAsync(int id, CancellationToken cancellationToken)
    {
        return await _context.WorkDomains
            .Where(w => w.WorkDomainId == id)
            .Select(w => new WorkDomainDetailsResponse
            {
                WorkDomainId = w.WorkDomainId,
                Code = w.Code,
                NameEn = w.NameEn,
                NameAr = w.NameAr,
                DepartmentId = w.OwnerDepartmentId,
                DepartmentName = w.OwnerDepartment.NameEn,
                CompanyId = w.CompanyId,
                CompanyName = w.Company.NameEn,
                IsActive = w.IsActive,
                TicketsEnabled = w.TicketsEnabled,
                TasksEnabled = w.TasksEnabled,
                ProjectsEnabled = w.ProjectsEnabled,
                EvaluationEnabled = w.EvaluationEnabled,
                AllowSelfClaim = w.AllowSelfClaim,
                RequireReassignReason = w.RequireReassignReason,
                Staff = w.Staff
                    .Where(s => s.ValidTo == null)
                    .OrderBy(s => s.Role).ThenBy(s => s.Employee.NameEn).ThenBy(s => s.EmployeeId)
                    .Select(s => new WorkDomainStaffResponse
                    {
                        WorkDomainStaffId = s.WorkDomainStaffId,
                        EmployeeId = s.EmployeeId,
                        EmployeeCode = s.Employee.EmployeeCode,
                        NameEn = s.Employee.NameEn,
                        JobTitleName = s.Employee.JobTitle.NameEn,
                        Role = s.Role
                    }).ToList()
            })
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<WorkDomainSetup> GetSetupAsync(int id, CancellationToken cancellationToken)
    {
        // Five yes-or-no answers in one question to the database.
        return await _context.WorkDomains
            .Where(w => w.WorkDomainId == id)
            .Select(w => new WorkDomainSetup(
                _context.Teams.Any(t => t.DepartmentId == w.OwnerDepartmentId && t.IsActive && t.Members.Any(m => m.ValidTo == null))
                    || _context.Employees.Any(e => e.DepartmentId == w.OwnerDepartmentId && e.IsActive && e.PositionLevel == PositionLevel.Supervisor),
                w.Staff.Any(s => s.Role == WorkDomainRole.Admin && s.ValidTo == null),
                w.Statuses.Any(s => s.IsActive && s.Transitions.Any(t => t.IsActive)),
                w.Priorities.Any(),
                w.Categories.Any(c => c.IsActive) && w.TicketTypes.Any()))
            .FirstAsync(cancellationToken);
    }

    public async Task<List<PossibleStaffResponse>> GetPossibleStaffAsync(int departmentId, CancellationToken cancellationToken)
    {
        return await _context.Employees
            .Where(e => e.DepartmentId == departmentId && e.IsActive)
            .OrderBy(e => e.NameEn).ThenBy(e => e.EmployeeId)
            .Select(e => new PossibleStaffResponse { EmployeeId = e.EmployeeId, EmployeeCode = e.EmployeeCode, NameEn = e.NameEn, JobTitleName = e.JobTitle.NameEn })
            .ToListAsync(cancellationToken);
    }
    #endregion

    #region To change
    public async Task<WorkDomain?> FindAsync(int id, CancellationToken cancellationToken)
    {
        return await _context.WorkDomains.FirstOrDefaultAsync(w => w.WorkDomainId == id, cancellationToken);
    }

    public async Task<WorkDomainStaff?> FindStaffAsync(int staffId, CancellationToken cancellationToken)
    {
        return await _context.WorkDomainStaff.FirstOrDefaultAsync(s => s.WorkDomainStaffId == staffId, cancellationToken);
    }

    public async Task<List<WorkDomainStaff>> FindCurrentRolesAsync(int employeeId, CancellationToken cancellationToken)
    {
        return await _context.WorkDomainStaff
            .Include(s => s.WorkDomain)
            .Where(s => s.EmployeeId == employeeId && s.ValidTo == null)
            .ToListAsync(cancellationToken);
    }

    public void Add(WorkDomain domain)
    {
        _context.WorkDomains.Add(domain);
    }

    public void AddStaff(WorkDomainStaff staff)
    {
        _context.WorkDomainStaff.Add(staff);
    }
    #endregion

    #region To check
    public async Task<bool> ExistsForDepartmentAsync(int departmentId, CancellationToken cancellationToken)
    {
        return await _context.WorkDomains.AnyAsync(w => w.OwnerDepartmentId == departmentId, cancellationToken);
    }

    public async Task<bool> CodeExistsAsync(string code, CancellationToken cancellationToken)
    {
        return await _context.WorkDomains.AnyAsync(w => w.Code == code, cancellationToken);
    }
    #endregion
}
