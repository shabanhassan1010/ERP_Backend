#region
using System.Linq.Expressions;
using ErpSystem.Application.Common.Models;
using ErpSystem.Application.Features.Companies.DTOs;
using ErpSystem.Application.Interfaces.IRepository;
using ErpSystem.Domain.Models.Organisation;
using ErpSystem.Infrastructure.DBContext;
using Microsoft.EntityFrameworkCore;
#endregion

namespace ErpSystem.Infrastructure.Repositories;

public class CompanyRepository : ICompanyRepository
{
    private readonly ErpSystemDbContext _context;

    public CompanyRepository(ErpSystemDbContext context)
    {
        _context = context;
    }

    #region To show
    // Expression = EF Core turns it into SQL, so only these columns are read.
    private static readonly Expression<Func<Company, CompanyResponse>> ToResponse = c => new CompanyResponse
    {
        CompanyId = c.CompanyId,
        Code = c.Code,
        NameEn = c.NameEn,
        NameAr = c.NameAr,
        ParentCompanyId = c.ParentCompanyId,
        ParentCompanyName = c.ParentCompany == null ? null : c.ParentCompany.NameEn,
        IsActive = c.IsActive
    };

    public async Task<PagedResult<CompanyResponse>> GetPageAsync(PagedQuery query, CancellationToken cancellationToken)
    {
        var companies = _context.Companies.AsQueryable();

        if (query.IsActive is not null)
            companies = companies.Where(c => c.IsActive == query.IsActive);

        var search = query.Search?.Trim();
        if (!string.IsNullOrEmpty(search))
            companies = companies.Where(c => c.Code.Contains(search) || c.NameEn.Contains(search) || c.NameAr!.Contains(search));

        return await companies
            .OrderBy(c => c.NameEn).ThenBy(c => c.CompanyId)
            .Select(ToResponse)
            .ToPageAsync(query, cancellationToken);
    }

    public async Task<CompanyResponse?> GetAsync(int id, CancellationToken cancellationToken)
    {
        return await _context.Companies.Where(c => c.CompanyId == id).Select(ToResponse).FirstOrDefaultAsync(cancellationToken);
    }
    #endregion

    #region To change
    // Not AsNoTracking: EF Core must see what we change, to save it.
    public async Task<Company?> FindAsync(int id, CancellationToken cancellationToken)
    {
        return await _context.Companies.FirstOrDefaultAsync(c => c.CompanyId == id, cancellationToken);
    }

    public void Add(Company company)
    {
        _context.Companies.Add(company);
    }
    #endregion

    #region To check
    public async Task<bool> CodeExistsAsync(string code, int exceptId, CancellationToken cancellationToken)
    {
        return await _context.Companies.AnyAsync(c => c.Code == code && c.CompanyId != exceptId, cancellationToken);
    }

    public async Task<Dictionary<int, int?>> GetParentsAsync(CancellationToken cancellationToken)
    {
        return await _context.Companies.ToDictionaryAsync(c => c.CompanyId, c => c.ParentCompanyId, cancellationToken);
    }

    public async Task<CompanyUses> GetActiveUsesAsync(int id, CancellationToken cancellationToken)
    {
        // Four counts in one question to the database. Teams and work domains belong to a department, so the departments cover them.
        return await _context.Companies
            .Where(c => c.CompanyId == id)
            .Select(c => new CompanyUses(
                c.SubCompanies.Count(s => s.IsActive),
                c.Branches.Count(b => b.IsActive),
                c.Departments.Count(d => d.IsActive),
                c.Employees.Count(e => e.IsActive)))
            .FirstAsync(cancellationToken);
    }
    #endregion
}
