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

    // Does the department have a manager, or a supervisor, in HR_DEPARTMENT_ROLE today?
    Task<bool> HasCurrentRoleAsync(int id, PositionLevel level, CancellationToken cancellationToken);

    // Call it inside a transaction. Two people who add an employee at the same moment wait for each other here.
    Task<int> TakeNextEmployeeNumberAsync(int id, CancellationToken cancellationToken);
}
