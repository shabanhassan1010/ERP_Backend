#region
using ErpSystem.Application.Common.Models;
using ErpSystem.Application.Features.Companies.DTOs;
using ErpSystem.Domain.Models.Organisation;
#endregion

namespace ErpSystem.Application.Interfaces.IRepository;

public interface ICompanyRepository
{
    // To show
    Task<PagedResult<CompanyResponse>> GetPageAsync(PagedQuery query, CancellationToken cancellationToken);
    Task<CompanyResponse?> GetAsync(int id, CancellationToken cancellationToken);

    // To change
    Task<Company?> FindAsync(int id, CancellationToken cancellationToken);
    void Add(Company company);

    // To check
    Task<bool> CodeExistsAsync(string code, int exceptId, CancellationToken cancellationToken);   // exceptId = the company we are editing
    Task<Dictionary<int, int?>> GetParentsAsync(CancellationToken cancellationToken);              // company id, then the id of its parent
    Task<CompanyUses> GetActiveUsesAsync(int id, CancellationToken cancellationToken);
}
