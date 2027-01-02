using ErpSystem.Application.Interfaces.IRepository;

namespace ErpSystem.Application.Interfaces;

// All the repositories in one place, and one save for everything the handler changed.
public interface IUnitOfWork
{
    IUserRepository Users { get; }
    IRefreshTokenRepository RefreshTokens { get; }
    ICompanyRepository Companies { get; }
    IBranchRepository Branches { get; }
    IDepartmentRepository Departments { get; }
    IJobTitleRepository JobTitles { get; }
    IEmployeeRepository Employees { get; }
    ITeamRepository Teams { get; }
    IWorkDomainRepository WorkDomains { get; }
    INotificationRepository Notifications { get; }
    IDashboardRepository Dashboard { get; }

    Task<int> SaveChangesAsync(CancellationToken cancellationToken);

    // For work with more than one save: all of it is kept, or nothing.
    Task ExecuteInTransactionAsync(Func<Task> work, CancellationToken cancellationToken);
}
