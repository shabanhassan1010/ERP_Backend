using ErpSystem.Application.Features.Dashboard;
using ErpSystem.Application.Features.Dashboard.DTOs;

namespace ErpSystem.Application.Interfaces.IRepository;

// Reads only. Who may see what is decided in DashboardQueryHandler.
public interface IDashboardRepository
{
    Task<LoginsDashboard> GetLoginsAsync(CancellationToken cancellationToken);

    // The active companies with their active departments, by name. companyIds = only these, null = all.
    Task<List<CompanyDashboard>> GetCompaniesAsync(List<int>? companyIds, DateRange range, CancellationToken cancellationToken);

    Task<DepartmentDashboard?> GetDepartmentAsync(int departmentId, DateRange range, CancellationToken cancellationToken);   // null = does not exist
    Task<PeopleDashboard> GetTeamAsync(int managerEmployeeId, DateRange range, CancellationToken cancellationToken);
}
