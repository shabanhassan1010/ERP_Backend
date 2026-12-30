#region
using System.Linq.Expressions;
using ErpSystem.Application.Common.Models;
using ErpSystem.Application.Features.Departments.DTOs;
using ErpSystem.Application.Interfaces.IRepository;
using ErpSystem.Domain.Enums;
using ErpSystem.Domain.Models.Organisation;
using ErpSystem.Infrastructure.DBContext;
using Microsoft.EntityFrameworkCore;
#endregion

namespace ErpSystem.Infrastructure.Repositories;

public class DepartmentRepository : IDepartmentRepository
{
    private readonly ErpSystemDbContext _context;

    public DepartmentRepository(ErpSystemDbContext context)
    {
        _context = context;
    }

    #region To show
    // Expression = EF Core turns it into SQL, so only these columns are read.
    private static readonly Expression<Func<Department, DepartmentResponse>> ToResponse = d => new DepartmentResponse
    {
        DepartmentId = d.DepartmentId,
        CompanyId = d.CompanyId,
        CompanyName = d.Company.NameEn,
        BranchId = d.BranchId,
        BranchName = d.Branch == null ? null : d.Branch.NameEn,
        Code = d.Code,
        NameEn = d.NameEn,
        NameAr = d.NameAr,
        IsActive = d.IsActive
    };

    public async Task<PagedResult<DepartmentResponse>> GetPageAsync(PagedQuery query, int? companyId, int? branchId, CancellationToken cancellationToken)
    {
        var departments = _context.Departments.AsQueryable();

        if (companyId is not null)
            departments = departments.Where(d => d.CompanyId == companyId);

        if (branchId is not null)
            departments = departments.Where(d => d.BranchId == branchId);

        if (query.IsActive is not null)
            departments = departments.Where(d => d.IsActive == query.IsActive);

        var search = query.Search?.Trim();
        if (!string.IsNullOrEmpty(search))
            departments = departments.Where(d => d.Code.Contains(search) || d.NameEn.Contains(search) || d.NameAr!.Contains(search));

        return await departments
            .OrderBy(d => d.NameEn).ThenBy(d => d.DepartmentId)
            .Select(ToResponse)
            .ToPageAsync(query, cancellationToken);
    }

    public async Task<DepartmentResponse?> GetAsync(int id, CancellationToken cancellationToken)
    {
        return await _context.Departments.Where(d => d.DepartmentId == id).Select(ToResponse).FirstOrDefaultAsync(cancellationToken);
    }
    #endregion

    #region To change
    // Not AsNoTracking: EF Core must see what we change, to save it.
    public async Task<Department?> FindAsync(int id, CancellationToken cancellationToken)
    {
        return await _context.Departments.FirstOrDefaultAsync(d => d.DepartmentId == id, cancellationToken);
    }

    public void Add(Department department)
    {
        _context.Departments.Add(department);
    }
    #endregion

    #region To check
    public async Task<bool> CodeExistsAsync(int companyId, string code, int exceptId, CancellationToken cancellationToken)
    {
        return await _context.Departments.AnyAsync(d => d.CompanyId == companyId && d.Code == code && d.DepartmentId != exceptId, cancellationToken);
    }

    public async Task<DepartmentUses> GetActiveUsesAsync(int id, CancellationToken cancellationToken)
    {
        // Three counts in one question to the database.
        return await _context.Departments
            .Where(d => d.DepartmentId == id)
            .Select(d => new DepartmentUses(
                d.Employees.Count(e => e.IsActive),
                _context.Teams.Count(t => t.DepartmentId == id && t.IsActive),
                _context.WorkDomains.Count(w => w.OwnerDepartmentId == id && w.IsActive)))
            .FirstAsync(cancellationToken);
    }
    #endregion

    #region Who leads the department
    public async Task<List<DepartmentRole>> FindCurrentRolesAsync(int id, PositionLevel level, CancellationToken cancellationToken)
    {
        return await _context.DepartmentRoles
            .Include(r => r.Employee)
            .Where(r => r.DepartmentId == id && r.ValidTo == null && (level == PositionLevel.Manager ? r.IsManager : r.IsSupervisor))
            .ToListAsync(cancellationToken);
    }

    public void AddRole(DepartmentRole role)
    {
        _context.DepartmentRoles.Add(role);
    }

    public async Task LockAsync(int id, CancellationToken cancellationToken)
    {
        // Changes nothing, but SQL Server keeps the row locked until the transaction ends. A new employee locks the same row.
        await _context.Departments
            .Where(d => d.DepartmentId == id)
            .ExecuteUpdateAsync(update => update.SetProperty(d => d.LastEmployeeNumber, d => d.LastEmployeeNumber), cancellationToken);
    }

    public async Task LockAllAsync(int companyId, CancellationToken cancellationToken)
    {
        // The smaller id first, as in a transfer. So the two never wait for each other forever.
        var ids = await _context.Departments.Where(d => d.CompanyId == companyId).OrderBy(d => d.DepartmentId).Select(d => d.DepartmentId).ToListAsync(cancellationToken);
        foreach (var id in ids)
            await LockAsync(id, cancellationToken);
    }
    #endregion

    #region Employee number
    public async Task<int> TakeNextEmployeeNumberAsync(int id, CancellationToken cancellationToken)
    {
        // One UPDATE in the database, not "read, add 1, save". It locks the row until the transaction ends, so nobody gets the same number.
        await _context.Departments
            .Where(d => d.DepartmentId == id)
            .ExecuteUpdateAsync(update => update.SetProperty(d => d.LastEmployeeNumber, d => d.LastEmployeeNumber + 1), cancellationToken);

        return await _context.Departments.Where(d => d.DepartmentId == id).Select(d => d.LastEmployeeNumber).FirstAsync(cancellationToken);
    }
    #endregion
}
