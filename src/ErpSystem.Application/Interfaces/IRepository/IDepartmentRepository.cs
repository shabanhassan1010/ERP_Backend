#region
using ErpSystem.Application.Common.Models;
using ErpSystem.Application.Features.Departments.DTOs;
using ErpSystem.Domain.Enums;
using ErpSystem.Domain.Models.Organisation;
#endregion

namespace ErpSystem.Application.Interfaces.IRepository;

public interface IDepartmentRepository
{
    // To show
    Task<PagedResult<DepartmentResponse>> GetPageAsync(PagedQuery query, int? companyId, int? branchId, CancellationToken cancellationToken);
    Task<DepartmentResponse?> GetAsync(int id, CancellationToken cancellationToken);

    // To change
    Task<Department?> FindAsync(int id, CancellationToken cancellationToken);
    void Add(Department department);

    // To check
    Task<bool> CodeExistsAsync(int companyId, string code, int exceptId, CancellationToken cancellationToken);   // exceptId = the department we are editing
    Task<DepartmentUses> GetActiveUsesAsync(int id, CancellationToken cancellationToken);

    // The rows of HR_DEPARTMENT_ROLE that have no end date, each with its employee. level = Manager or Supervisor.
    Task<List<DepartmentRole>> FindCurrentRolesAsync(int id, PositionLevel level, CancellationToken cancellationToken);
    void AddRole(DepartmentRole role);

    // Call it first inside a transaction that changes who leads the department or who reports to whom. The next one waits here.
    Task LockAsync(int id, CancellationToken cancellationToken);

    // The same for every department of the company, for a new owner.
    Task LockAllAsync(int companyId, CancellationToken cancellationToken);

    // Call it inside a transaction. Two people who add an employee at the same moment wait for each other here.
    Task<int> TakeNextEmployeeNumberAsync(int id, CancellationToken cancellationToken);
}
