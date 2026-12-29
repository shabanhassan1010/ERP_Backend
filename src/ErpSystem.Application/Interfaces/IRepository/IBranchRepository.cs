#region
using ErpSystem.Application.Common.Models;
using ErpSystem.Application.Features.Branches.DTOs;
using ErpSystem.Domain.Models.Organisation;
#endregion

namespace ErpSystem.Application.Interfaces.IRepository;

public interface IBranchRepository
{
    // To show
    Task<PagedResult<BranchResponse>> GetPageAsync(PagedQuery query, int? companyId, CancellationToken cancellationToken);
    Task<BranchResponse?> GetAsync(int id, CancellationToken cancellationToken);

    // To change
    Task<Branch?> FindAsync(int id, CancellationToken cancellationToken);
    void Add(Branch branch);

    // To check
    Task<bool> NameExistsAsync(int companyId, string nameEn, int exceptId, CancellationToken cancellationToken);   // exceptId = the branch we are editing
    Task<int> CountActiveDepartmentsAsync(int id, CancellationToken cancellationToken);
}
