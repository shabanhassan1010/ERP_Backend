#region
using System.Linq.Expressions;
using ErpSystem.Application.Common.Models;
using ErpSystem.Application.Features.Employees.DTOs;
using ErpSystem.Application.Interfaces;
using ErpSystem.Application.Interfaces.IRepository;
using ErpSystem.Domain.Enums;
using ErpSystem.Domain.Exceptions;
using ErpSystem.Domain.Models.Organisation;
using ErpSystem.Infrastructure.DBContext;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
#endregion

namespace ErpSystem.Infrastructure.Repositories;

public class EmployeeRepository : IEmployeeRepository
{
    private readonly ErpSystemDbContext _context;
    private readonly ICurrentUser _currentUser;
    private readonly TimeProvider _timeProvider;

    public EmployeeRepository(ErpSystemDbContext context, ICurrentUser currentUser, TimeProvider timeProvider)
    {
        _context = context;
        _currentUser = currentUser;
        _timeProvider = timeProvider;
    }

    #region To show
    // Expression = EF Core turns it into SQL, so only these columns are read.
    private static readonly Expression<Func<Employee, EmployeeResponse>> ToResponse = e => new EmployeeResponse
    {
        EmployeeId = e.EmployeeId,
        EmployeeCode = e.EmployeeCode,
        NameEn = e.NameEn,
        NameAr = e.NameAr,
        Email = e.Email,
        HireDate = e.HireDate,
        CompanyId = e.CompanyId,
        CompanyName = e.Company.NameEn,
        DepartmentId = e.DepartmentId,
        DepartmentName = e.Department.NameEn,
        JobTitleId = e.JobTitleId,
        JobTitleName = e.JobTitle.NameEn,
        PositionLevel = e.PositionLevel,
        ManagerEmployeeId = e.ManagerEmployeeId,
        ManagerName = e.Manager == null ? null : e.Manager.NameEn,
        HasLogin = e.UserId != null,
        IsActive = e.IsActive,
        LeftOn = e.Exits.Where(x => x.ReturnedOn == null).Select(x => (DateOnly?)x.LeftOn).FirstOrDefault(),
        OldCodes = e.Transfers.OrderByDescending(t => t.EmployeeTransferId).Select(t => t.OldEmployeeCode).ToList()
    };

    public async Task<PagedResult<EmployeeResponse>> GetPageAsync(PagedQuery query, int? companyId, int? departmentId, bool? hasLogin, CancellationToken cancellationToken)
    {
        var employees = _context.Employees.AsQueryable();

        if (companyId is not null)
            employees = employees.Where(e => e.CompanyId == companyId);

        if (departmentId is not null)
            employees = employees.Where(e => e.DepartmentId == departmentId);

        if (hasLogin is not null)
            employees = employees.Where(e => (e.UserId != null) == hasLogin);

        if (query.IsActive is not null)
            employees = employees.Where(e => e.IsActive == query.IsActive);

        var search = query.Search?.Trim();
        if (!string.IsNullOrEmpty(search))
            employees = employees.Where(e => e.EmployeeCode.Contains(search) || e.NameEn.Contains(search) || e.NameAr!.Contains(search)
                || e.Transfers.Any(t => t.OldEmployeeCode.Contains(search)));

        return await employees
            .OrderBy(e => e.NameEn).ThenBy(e => e.EmployeeId)
            .Select(ToResponse)
            .ToPageAsync(query, cancellationToken);
    }

    public async Task<EmployeeResponse?> GetAsync(int id, CancellationToken cancellationToken)
    {
        return await _context.Employees.Where(e => e.EmployeeId == id).Select(ToResponse).FirstOrDefaultAsync(cancellationToken);
    }
    #endregion

    #region Who can be a manager
    private static readonly Expression<Func<Employee, PossibleManagerResponse>> ToPossibleManager = e => new PossibleManagerResponse
    {
        EmployeeId = e.EmployeeId,
        EmployeeCode = e.EmployeeCode,
        NameEn = e.NameEn,
        PositionLevel = e.PositionLevel
    };

    public async Task<List<PossibleManagerResponse>> GetActiveInDepartmentAsync(int departmentId, PositionLevel level, CancellationToken cancellationToken)
    {
        return await _context.Employees
            .Where(e => e.DepartmentId == departmentId && e.PositionLevel == level && e.IsActive)
            .OrderBy(e => e.NameEn).ThenBy(e => e.EmployeeId)
            .Select(ToPossibleManager)
            .ToListAsync(cancellationToken);
    }

    public async Task<PositionLevel?> GetPositionOfLoginAsync(Guid userId, CancellationToken cancellationToken)
    {
        return await _context.Employees
            .Where(e => e.UserId == userId)
            .Select(e => (PositionLevel?)e.PositionLevel)
            .SingleOrDefaultAsync(cancellationToken);
    }

    public async Task<int?> GetFirstActiveIdAsync(int departmentId, PositionLevel level, CancellationToken cancellationToken)
    {
        return await _context.Employees
            .Where(e => e.DepartmentId == departmentId && e.PositionLevel == level && e.IsActive)
            .OrderBy(e => e.EmployeeId)
            .Select(e => (int?)e.EmployeeId)
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<PossibleManagerResponse?> GetActiveOwnerAsync(int companyId, CancellationToken cancellationToken)
    {
        return await _context.Employees
            .Where(e => e.CompanyId == companyId && e.PositionLevel == PositionLevel.Owner && e.IsActive)
            .Select(ToPossibleManager)
            .FirstOrDefaultAsync(cancellationToken);
    }
    #endregion

    #region To change
    public async Task<List<Employee>> FindReportsAsync(int managerEmployeeId, CancellationToken cancellationToken)
    {
        return await _context.Employees
            .Where(e => e.ManagerEmployeeId == managerEmployeeId)
            .OrderBy(e => e.NameEn).ThenBy(e => e.EmployeeId)
            .ToListAsync(cancellationToken);
    }

    // Not AsNoTracking: EF Core must see what we change, to save it.
    public async Task<Employee?> FindAsync(int id, CancellationToken cancellationToken)
    {
        return await _context.Employees.FirstOrDefaultAsync(e => e.EmployeeId == id, cancellationToken);
    }

    public void Add(Employee employee)
    {
        _context.Employees.Add(employee);
    }

    public async Task<List<Employee>> FindWaitingForAsync(int departmentId, PositionLevel level, CancellationToken cancellationToken)
    {
        // A smaller number is a higher position. For a new supervisor (3): the employees (4) who report to a manager (2) or the owner (1).
        return await _context.Employees
            .Where(e => e.DepartmentId == departmentId && e.IsActive && e.PositionLevel > level && e.ManagerLevel < level)
            .OrderBy(e => e.NameEn)
            .ToListAsync(cancellationToken);
    }
    #endregion

    #region Leaving, coming back and moving
    public async Task<EmployeeExit?> FindOpenExitAsync(int employeeId, CancellationToken cancellationToken)
    {
        return await _context.EmployeeExits.FirstOrDefaultAsync(x => x.EmployeeId == employeeId && x.ReturnedOn == null, cancellationToken);
    }

    public async Task<DateOnly?> GetWorksHereFromAsync(int employeeId, CancellationToken cancellationToken)
    {
        var days = await _context.Employees
            .Where(e => e.EmployeeId == employeeId)
            .Select(e => new { e.HireDate, ReturnedOn = e.Exits.Max(x => x.ReturnedOn), MovedOn = e.Transfers.Max(t => (DateOnly?)t.TransferredOn) })
            .FirstAsync(cancellationToken);
        return new[] { days.HireDate, days.ReturnedOn, days.MovedOn }.Max();   // Max leaves out the empty ones
    }

    public void AddExit(EmployeeExit exit)
    {
        _context.EmployeeExits.Add(exit);
    }

    public void AddTransfer(EmployeeTransfer transfer)
    {
        _context.EmployeeTransfers.Add(transfer);
    }
    #endregion

    #region Login
    public async Task<Guid?> GetLoginIdAsync(int employeeId, CancellationToken cancellationToken)
    {
        return await _context.Employees.Where(e => e.EmployeeId == employeeId).Select(e => e.UserId).FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<bool> TryLinkLoginAsync(int employeeId, Guid userId, CancellationToken cancellationToken)
    {
        var now = _timeProvider.GetUtcNow().UtcDateTime;
        var changedBy = _currentUser.EmployeeId;
        try
        {
            // The condition and the change are one UPDATE. When two admins come together, the second finds that UserId is not empty any more.
            // It does not pass through SaveChanges, so it fills UpdatedAt and UpdatedBy itself.
            var rows = await _context.Employees
                .Where(e => e.EmployeeId == employeeId && e.UserId == null && e.IsActive)
                .ExecuteUpdateAsync(update => update
                    .SetProperty(e => e.UserId, userId)
                    .SetProperty(e => e.UpdatedAt, now)
                    .SetProperty(e => e.UpdatedBy, changedBy), cancellationToken);
            return rows == 1;
        }
        catch (SqlException exception) when (exception.IsDuplicate())
        {
            throw new ConflictException("This login already belongs to an employee.");
        }
    }
    #endregion

    #region To check
    public async Task<bool> CodeExistsAsync(string code, CancellationToken cancellationToken)
    {
        return await _context.Employees.AnyAsync(e => e.EmployeeCode == code, cancellationToken)
            || await _context.EmployeeTransfers.AnyAsync(t => t.OldEmployeeCode == code, cancellationToken);
    }
    #endregion
}
