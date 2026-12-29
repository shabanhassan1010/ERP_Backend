#region
using ErpSystem.Application.Common.Models;
using ErpSystem.Application.Features.JobTitles.DTOs;
using ErpSystem.Domain.Models.Organisation;
#endregion

namespace ErpSystem.Application.Interfaces.IRepository;

public interface IJobTitleRepository
{
    // To show
    Task<PagedResult<JobTitleResponse>> GetPageAsync(PagedQuery query, CancellationToken cancellationToken);
    Task<JobTitleResponse?> GetAsync(int id, CancellationToken cancellationToken);

    // To change
    Task<JobTitle?> FindAsync(int id, CancellationToken cancellationToken);
    void Add(JobTitle jobTitle);

    // To check
    Task<bool> NameExistsAsync(string nameEn, int exceptId, CancellationToken cancellationToken);   // exceptId = the job title we are editing
    Task<int> CountEmployeesAsync(int id, bool activeOnly, CancellationToken cancellationToken);
}
