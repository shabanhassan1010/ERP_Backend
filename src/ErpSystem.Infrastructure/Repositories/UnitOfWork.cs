using ErpSystem.Application.Interfaces;
using ErpSystem.Application.Interfaces.IRepository;
using ErpSystem.Domain.Exceptions;
using ErpSystem.Domain.Models.Common;
using ErpSystem.Infrastructure.DBContext;
using Microsoft.EntityFrameworkCore;

namespace ErpSystem.Infrastructure.Repositories;

public class UnitOfWork : IUnitOfWork
{
    private readonly ErpSystemDbContext _context;
    private readonly ICurrentUser _currentUser;
    private readonly TimeProvider _timeProvider;

    public IUserRepository Users { get; }
    public IRefreshTokenRepository RefreshTokens { get; }
    public ICompanyRepository Companies { get; }
    public IBranchRepository Branches { get; }
    public IDepartmentRepository Departments { get; }
    public IJobTitleRepository JobTitles { get; }
    public IEmployeeRepository Employees { get; }
    public ITeamRepository Teams { get; }
    public IWorkDomainRepository WorkDomains { get; }
    public INotificationRepository Notifications { get; }
    public IDashboardRepository Dashboard { get; }

    public UnitOfWork(ErpSystemDbContext context, ICurrentUser currentUser, TimeProvider timeProvider,
                      IUserRepository users, IRefreshTokenRepository refreshTokens, ICompanyRepository companies, IBranchRepository branches,
                      IDepartmentRepository departments, IJobTitleRepository jobTitles, IEmployeeRepository employees,
                      ITeamRepository teams, IWorkDomainRepository workDomains, INotificationRepository notifications, IDashboardRepository dashboard)
    {
        _context = context;
        _currentUser = currentUser;
        _timeProvider = timeProvider;
        Users = users;
        RefreshTokens = refreshTokens;
        Companies = companies;
        Branches = branches;
        Departments = departments;
        JobTitles = jobTitles;
        Employees = employees;
        Teams = teams;
        WorkDomains = workDomains;
        Notifications = notifications;
        Dashboard = dashboard;
    }

    public async Task<int> SaveChangesAsync(CancellationToken cancellationToken)
    {
        FillAuditColumns();
        try
        {
            return await _context.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            // A row with a RowVersion was changed after we read it, in the same moment. EF Core checks it at the save.
            throw new ConcurrencyException();
        }
        catch (DbUpdateException exception) when (exception.IsDuplicate())
        {
            // The handlers check first and say which field it is. This is for two people who save the same value at the same moment.
            throw new ConflictException("Somebody has just saved the same value. Check the list, then try again.");
        }
    }

    public async Task ExecuteInTransactionAsync(Func<Task> work, CancellationToken cancellationToken)
    {
        // If work throws, we never reach Commit, and the database takes everything back.
        await using var transaction = await _context.Database.BeginTransactionAsync(cancellationToken);
        await work();
        await transaction.CommitAsync(cancellationToken);
    }

    // Who made the row and who changed it last. In one place, so no handler can forget it. CreatedAt is filled by the database.
    private void FillAuditColumns()
    {
        foreach (var entry in _context.ChangeTracker.Entries<AuditableEntity>())
        {
            if (entry.State == EntityState.Added)
            {
                entry.Entity.CreatedBy = _currentUser.EmployeeId;
            }
            else if (entry.State == EntityState.Modified)
            {
                entry.Entity.UpdatedAt = _timeProvider.GetUtcNow().UtcDateTime;
                entry.Entity.UpdatedBy = _currentUser.EmployeeId;
            }
        }
    }
}
