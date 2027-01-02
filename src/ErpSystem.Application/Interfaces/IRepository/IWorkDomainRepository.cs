using ErpSystem.Application.Features.WorkDomains.DTOs;
using ErpSystem.Domain.Models.WorkDomains;

namespace ErpSystem.Application.Interfaces.IRepository;

public interface IWorkDomainRepository
{
    // To show
    Task<List<WorkDomainResponse>> GetAllAsync(int? onlyDepartmentId, CancellationToken cancellationToken);   // null = every department
    Task<WorkDomainDetailsResponse?> GetAsync(int id, CancellationToken cancellationToken);   // without the checklist
    Task<WorkDomainSetup> GetSetupAsync(int id, CancellationToken cancellationToken);
    Task<List<PossibleStaffResponse>> GetPossibleStaffAsync(int departmentId, CancellationToken cancellationToken);

    // To change
    Task<WorkDomain?> FindAsync(int id, CancellationToken cancellationToken);
    Task<WorkDomainStaff?> FindStaffAsync(int staffId, CancellationToken cancellationToken);
    Task<List<WorkDomainStaff>> FindCurrentRolesAsync(int employeeId, CancellationToken cancellationToken);   // each with its work domain
    void Add(WorkDomain domain);
    void AddStaff(WorkDomainStaff staff);

    // To check
    Task<bool> ExistsForDepartmentAsync(int departmentId, CancellationToken cancellationToken);
    Task<bool> CodeExistsAsync(string code, CancellationToken cancellationToken);
}
