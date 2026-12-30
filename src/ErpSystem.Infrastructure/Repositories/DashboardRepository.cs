#region
using ErpSystem.Application.Features.Dashboard;
using ErpSystem.Application.Features.Dashboard.DTOs;
using ErpSystem.Application.Interfaces.IRepository;
using ErpSystem.Domain.Enums;
using ErpSystem.Domain.Models.Organisation;
using ErpSystem.Infrastructure.DBContext;
using Microsoft.EntityFrameworkCore;
#endregion

namespace ErpSystem.Infrastructure.Repositories;

public class DashboardRepository : IDashboardRepository
{
    private readonly ErpSystemDbContext _context;
    private readonly TimeProvider _timeProvider;

    public DashboardRepository(ErpSystemDbContext context, TimeProvider timeProvider)
    {
        _context = context;
        _timeProvider = timeProvider;
    }

    public async Task<LoginsDashboard> GetLoginsAsync(CancellationToken cancellationToken)
    {
        // The same meaning as the status in the list of logins (UserRepository).
        var now = _timeProvider.GetUtcNow();
        var disabledFrom = now.AddYears(1);

        // GroupBy one value = all the rows together, so SQL Server counts everything in one pass.
        var logins = await _context.Users
            .GroupBy(u => 1)
            .Select(all => new LoginsDashboard
            {
                Active = all.Count(u => u.LockoutEnd == null || u.LockoutEnd <= now),
                Locked = all.Count(u => u.LockoutEnd > now && u.LockoutEnd <= disabledFrom),
                Disabled = all.Count(u => u.LockoutEnd > disabledFrom),
                FirstPasswordNotChanged = all.Count(u => u.MustChangePassword && (u.LockoutEnd == null || u.LockoutEnd <= disabledFrom))
            })
            .FirstAsync(cancellationToken);   // never empty: the person who asks has a login

        logins.EmployeesWithoutLogin = await _context.Employees.CountAsync(e => e.IsActive && e.UserId == null, cancellationToken);
        return logins;
    }

    public async Task<List<CompanyDashboard>> GetCompaniesAsync(List<int>? companyIds, DateRange range, CancellationToken cancellationToken)
    {
        // Out of the record, because EF Core can't read its properties inside the query.
        var (from, to) = range;

        var companies = _context.Companies.Where(c => c.IsActive);
        if (companyIds is not null)
            companies = companies.Where(c => companyIds.Contains(c.CompanyId));

        return await companies
            .OrderBy(c => c.NameEn).ThenBy(c => c.CompanyId)
            .Select(c => new CompanyDashboard
            {
                CompanyId = c.CompanyId,
                CompanyName = c.NameEn,
                Departments = c.Departments
                    .Where(d => d.IsActive)
                    .OrderBy(d => d.NameEn).ThenBy(d => d.DepartmentId)
                    .Select(d => new DepartmentRow
                    {
                        DepartmentId = d.DepartmentId,
                        DepartmentName = d.NameEn,
                        // Manager (2) before owner (1).
                        ManagerName = d.Employees
                            .Where(e => e.IsActive && e.PositionLevel <= PositionLevel.Manager)
                            .OrderByDescending(e => e.PositionLevel)
                            .Select(e => e.NameEn)
                            .FirstOrDefault(),
                        Supervisors = d.Employees.Count(e => e.IsActive && e.PositionLevel == PositionLevel.Supervisor),
                        Employees = d.Employees.Count(e => e.IsActive),
                        Joined = d.Employees.Count(e => e.HireDate >= from && e.HireDate <= to)
                               + _context.EmployeeExits.Count(x => x.Employee.DepartmentId == d.DepartmentId && x.ReturnedOn >= from && x.ReturnedOn <= to),
                        Left = _context.EmployeeExits.Count(x => x.Employee.DepartmentId == d.DepartmentId && x.LeftOn >= from && x.LeftOn <= to),
                        MovedIn = _context.EmployeeTransfers.Count(t => t.ToDepartmentId == d.DepartmentId && t.TransferredOn >= from && t.TransferredOn <= to),
                        MovedOut = _context.EmployeeTransfers.Count(t => t.FromDepartmentId == d.DepartmentId && t.TransferredOn >= from && t.TransferredOn <= to),
                        WithoutHireDate = d.Employees.Count(e => e.IsActive && e.HireDate == null)
                    }).ToList()
            })
            .ToListAsync(cancellationToken);
    }

    public async Task<DepartmentDashboard?> GetDepartmentAsync(int departmentId, DateRange range, CancellationToken cancellationToken)
    {
        var department = await _context.Departments
            .Where(d => d.DepartmentId == departmentId)
            .Select(d => new DepartmentDashboard { DepartmentId = d.DepartmentId, DepartmentName = d.NameEn, CompanyName = d.Company.NameEn })
            .FirstOrDefaultAsync(cancellationToken);

        if (department is null)
            return null;

        await FillAsync(department, _context.Employees.Where(e => e.DepartmentId == departmentId), range, cancellationToken);
        var transfers = _context.EmployeeTransfers.Where(t => t.TransferredOn >= range.From && t.TransferredOn <= range.To);
        department.MovedIn = await ToChangesAsync(transfers.Where(t => t.ToDepartmentId == departmentId), cancellationToken);
        department.MovedOut = await ToChangesAsync(transfers.Where(t => t.FromDepartmentId == departmentId), cancellationToken);
        return department;
    }

    public async Task<PeopleDashboard> GetTeamAsync(int managerEmployeeId, DateRange range, CancellationToken cancellationToken)
    {
        // Somebody who left keeps their last manager, so they are still found here for the list Left.
        var team = new PeopleDashboard();
        await FillAsync(team, _context.Employees.Where(e => e.ManagerEmployeeId == managerEmployeeId), range, cancellationToken);
        return team;
    }

    #region Private Methods
    private static async Task FillAsync(PeopleDashboard dashboard, IQueryable<Employee> employees, DateRange range, CancellationToken cancellationToken)
    {
        var (from, to) = range;

        dashboard.People = await employees
            .Where(e => e.IsActive)
            .OrderBy(e => e.PositionLevel).ThenBy(e => e.NameEn).ThenBy(e => e.EmployeeId)
            .Select(e => new PersonRow
            {
                EmployeeId = e.EmployeeId,
                EmployeeCode = e.EmployeeCode,
                NameEn = e.NameEn,
                JobTitleName = e.JobTitle.NameEn,
                PositionLevel = e.PositionLevel,
                ManagerEmployeeId = e.ManagerEmployeeId,
                ManagerName = e.Manager == null ? null : e.Manager.NameEn
            })
            .ToListAsync(cancellationToken);

        // Joined = hired in this month, or came back in it.
        var hired = await employees
            .Where(e => e.HireDate >= from && e.HireDate <= to)
            .Select(e => new ChangeRow { EmployeeId = e.EmployeeId, EmployeeCode = e.EmployeeCode, NameEn = e.NameEn, Date = e.HireDate!.Value })
            .ToListAsync(cancellationToken);
        var returned = await employees
            .SelectMany(e => e.Exits.Where(x => x.ReturnedOn >= from && x.ReturnedOn <= to), (e, x) => new ChangeRow
            {
                EmployeeId = e.EmployeeId, EmployeeCode = e.EmployeeCode, NameEn = e.NameEn, Date = x.ReturnedOn!.Value
            })
            .ToListAsync(cancellationToken);
        var left = await employees
            .SelectMany(e => e.Exits.Where(x => x.LeftOn >= from && x.LeftOn <= to), (e, x) => new ChangeRow
            {
                EmployeeId = e.EmployeeId, EmployeeCode = e.EmployeeCode, NameEn = e.NameEn, Date = x.LeftOn
            })
            .ToListAsync(cancellationToken);

        dashboard.Joined = NewestFirst([.. hired, .. returned]);
        dashboard.Left = NewestFirst(left);
    }

    private static async Task<List<ChangeRow>> ToChangesAsync(IQueryable<EmployeeTransfer> transfers, CancellationToken cancellationToken)
    {
        return NewestFirst(await transfers
            .Select(t => new ChangeRow { EmployeeId = t.EmployeeId, EmployeeCode = t.Employee.EmployeeCode, NameEn = t.Employee.NameEn, Date = t.TransferredOn })
            .ToListAsync(cancellationToken));
    }

    private static List<ChangeRow> NewestFirst(List<ChangeRow> rows) => rows.OrderByDescending(r => r.Date).ThenBy(r => r.NameEn).ToList();
    #endregion
}
