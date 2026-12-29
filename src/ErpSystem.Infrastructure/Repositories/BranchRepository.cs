#region
using System.Linq.Expressions;
using ErpSystem.Application.Common.Models;
using ErpSystem.Application.Features.Branches.DTOs;
using ErpSystem.Application.Interfaces.IRepository;
using ErpSystem.Domain.Models.Organisation;
using ErpSystem.Infrastructure.DBContext;
using Microsoft.EntityFrameworkCore;
#endregion

namespace ErpSystem.Infrastructure.Repositories;

public class BranchRepository : IBranchRepository
{
    private readonly ErpSystemDbContext _context;

    public BranchRepository(ErpSystemDbContext context)
    {
        _context = context;
    }

    #region To show
    // Expression = EF Core turns it into SQL, so only these columns are read.
    private static readonly Expression<Func<Branch, BranchResponse>> ToResponse = b => new BranchResponse
    {
        BranchId = b.BranchId,
        CompanyId = b.CompanyId,
        CompanyName = b.Company.NameEn,
        NameEn = b.NameEn,
        NameAr = b.NameAr,
        IsActive = b.IsActive
    };

    public async Task<PagedResult<BranchResponse>> GetPageAsync(PagedQuery query, int? companyId, CancellationToken cancellationToken)
    {
        var branches = _context.Branches.AsQueryable();

        if (companyId is not null)
            branches = branches.Where(b => b.CompanyId == companyId);

        if (query.IsActive is not null)
            branches = branches.Where(b => b.IsActive == query.IsActive);

        var search = query.Search?.Trim();
        if (!string.IsNullOrEmpty(search))
            branches = branches.Where(b => b.NameEn.Contains(search) || b.NameAr!.Contains(search));

        return await branches
            .OrderBy(b => b.NameEn).ThenBy(b => b.BranchId)
            .Select(ToResponse)
            .ToPageAsync(query, cancellationToken);
    }

    public async Task<BranchResponse?> GetAsync(int id, CancellationToken cancellationToken)
    {
        return await _context.Branches.Where(b => b.BranchId == id).Select(ToResponse).FirstOrDefaultAsync(cancellationToken);
    }
    #endregion

    #region To change
    // Not AsNoTracking: EF Core must see what we change, to save it.
    public async Task<Branch?> FindAsync(int id, CancellationToken cancellationToken)
    {
        return await _context.Branches.FirstOrDefaultAsync(b => b.BranchId == id, cancellationToken);
    }

    public void Add(Branch branch)
    {
        _context.Branches.Add(branch);
    }
    #endregion

    #region To check
    public async Task<bool> NameExistsAsync(int companyId, string nameEn, int exceptId, CancellationToken cancellationToken)
    {
        return await _context.Branches.AnyAsync(b => b.CompanyId == companyId && b.NameEn == nameEn && b.BranchId != exceptId, cancellationToken);
    }

    public async Task<int> CountActiveDepartmentsAsync(int id, CancellationToken cancellationToken)
    {
        return await _context.Departments.CountAsync(d => d.BranchId == id && d.IsActive, cancellationToken);
    }
    #endregion
}
