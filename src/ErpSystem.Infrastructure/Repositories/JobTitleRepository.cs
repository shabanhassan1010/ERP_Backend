#region
using System.Linq.Expressions;
using ErpSystem.Application.Common.Models;
using ErpSystem.Application.Features.JobTitles.DTOs;
using ErpSystem.Application.Interfaces.IRepository;
using ErpSystem.Domain.Models.Organisation;
using ErpSystem.Infrastructure.DBContext;
using Microsoft.EntityFrameworkCore;
#endregion

namespace ErpSystem.Infrastructure.Repositories;

public class JobTitleRepository : IJobTitleRepository
{
    private readonly ErpSystemDbContext _context;

    public JobTitleRepository(ErpSystemDbContext context)
    {
        _context = context;
    }

    #region To show
    // Expression = EF Core turns it into SQL, so only these columns are read.
    private static readonly Expression<Func<JobTitle, JobTitleResponse>> ToResponse = j => new JobTitleResponse
    {
        JobTitleId = j.JobTitleId,
        NameEn = j.NameEn,
        NameAr = j.NameAr,
        PositionLevel = j.PositionLevel,
        IsActive = j.IsActive
    };

    public async Task<PagedResult<JobTitleResponse>> GetPageAsync(PagedQuery query, CancellationToken cancellationToken)
    {
        var jobTitles = _context.JobTitles.AsQueryable();

        if (query.IsActive is not null)
            jobTitles = jobTitles.Where(j => j.IsActive == query.IsActive);

        var search = query.Search?.Trim();
        if (!string.IsNullOrEmpty(search))
            jobTitles = jobTitles.Where(j => j.NameEn.Contains(search) || j.NameAr!.Contains(search));

        return await jobTitles
            .OrderBy(j => j.NameEn).ThenBy(j => j.JobTitleId)
            .Select(ToResponse)
            .ToPageAsync(query, cancellationToken);
    }

    public async Task<JobTitleResponse?> GetAsync(int id, CancellationToken cancellationToken)
    {
        return await _context.JobTitles.Where(j => j.JobTitleId == id).Select(ToResponse).FirstOrDefaultAsync(cancellationToken);
    }
    #endregion

    #region To change
    // Not AsNoTracking: EF Core must see what we change, to save it.
    public async Task<JobTitle?> FindAsync(int id, CancellationToken cancellationToken)
    {
        return await _context.JobTitles.FirstOrDefaultAsync(j => j.JobTitleId == id, cancellationToken);
    }

    public void Add(JobTitle jobTitle)
    {
        _context.JobTitles.Add(jobTitle);
    }
    #endregion

    #region To check
    public async Task<bool> NameExistsAsync(string nameEn, int exceptId, CancellationToken cancellationToken)
    {
        return await _context.JobTitles.AnyAsync(j => j.NameEn == nameEn && j.JobTitleId != exceptId, cancellationToken);
    }

    public async Task<int> CountEmployeesAsync(int id, bool activeOnly, CancellationToken cancellationToken)
    {
        return await _context.Employees.CountAsync(e => e.JobTitleId == id && (e.IsActive || !activeOnly), cancellationToken);
    }
    #endregion
}
