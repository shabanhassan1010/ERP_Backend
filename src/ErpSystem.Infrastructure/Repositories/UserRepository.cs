#region
using ErpSystem.Application.Common.Models;
using ErpSystem.Application.Features.Auth.DTOs;
using ErpSystem.Application.Features.Me.DTOs;
using ErpSystem.Application.Features.Users.DTOs;
using ErpSystem.Application.Interfaces.IRepository;
using ErpSystem.Domain.Enums;
using ErpSystem.Domain.Exceptions;
using ErpSystem.Domain.Identity;
using ErpSystem.Infrastructure.DBContext;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
#endregion

namespace ErpSystem.Infrastructure.Repositories;

public class UserRepository : IUserRepository
{
    #region Fields
    // The hash of a password that nobody has. static = made once. See CheckPasswordAsync.
    private static string? _fakeHash;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly ErpSystemDbContext _context;
    private readonly TimeProvider _timeProvider;
    #endregion

    #region Constructor
    public UserRepository(UserManager<ApplicationUser> userManager, ErpSystemDbContext context, TimeProvider timeProvider)
    {
        _userManager = userManager;
        _context = context;
        _timeProvider = timeProvider;
    }
    #endregion

    #region Sign in
    public async Task<ApplicationUser?> FindByUserNameOrEmailAsync(string userNameOrEmail)
    {
        // Both compare in capital letters, so Mona and mona are the same person.
        return await _userManager.FindByNameAsync(userNameOrEmail)
            ?? await _userManager.FindByEmailAsync(userNameOrEmail);
    }

    public async Task<ApplicationUser?> FindByIdAsync(Guid userId)
    {
        return await _userManager.FindByIdAsync(userId.ToString());
    }

    public async Task<bool> CheckPasswordAsync(ApplicationUser? user, string password)
    {
        if (user is not null)
            return await _userManager.CheckPasswordAsync(user, password);

        // No such login. Checking a hash is slow on purpose, so a quick answer here would tell an outsider that the name does not exist.
        // We check a fake hash instead, only to spend the same time.
        var nobody = new ApplicationUser();
        _fakeHash ??= _userManager.PasswordHasher.HashPassword(nobody, Guid.NewGuid().ToString());
        _userManager.PasswordHasher.VerifyHashedPassword(nobody, _fakeHash, password);
        return false;
    }

    // One UPDATE in the database, not "read, add 1, save": many tries at the same moment are all counted.
    // No CancellationToken: closing the connection quickly must not save a guess from being counted.
    public async Task<bool> RecordWrongPasswordAsync(Guid userId)
    {
        var now = _timeProvider.GetUtcNow();
        var maxTries = _userManager.Options.Lockout.MaxFailedAccessAttempts;
        DateTimeOffset? lockedUntil = now + _userManager.Options.Lockout.DefaultLockoutTimeSpan;

        await _context.Users
            .Where(u => u.Id == userId && (u.LockoutEnd == null || u.LockoutEnd <= now))   // never touches a login that is locked or disabled
            .ExecuteUpdateAsync(update => update
                .SetProperty(u => u.LockoutEnd, u => u.AccessFailedCount + 1 >= maxTries ? lockedUntil : u.LockoutEnd)
                .SetProperty(u => u.AccessFailedCount, u => u.AccessFailedCount + 1 >= maxTries ? 0 : u.AccessFailedCount + 1));

        return await _context.Users.AnyAsync(u => u.Id == userId && u.LockoutEnd > now);
    }

    public async Task ClearWrongPasswordsAsync(Guid userId)
    {
        await _context.Users
            .Where(u => u.Id == userId)
            .ExecuteUpdateAsync(update => update.SetProperty(u => u.AccessFailedCount, 0));
    }
    #endregion

    #region Every request
    public async Task<LoginState?> GetLoginStateAsync(Guid userId, CancellationToken cancellationToken)
    {
        var disabledFrom = DisabledFrom();
        return await _context.Users
            .Where(u => u.Id == userId)
            .Select(u => new LoginState(u.SecurityStamp, u.MustChangePassword, u.LockoutEnd != null && u.LockoutEnd > disabledFrom))
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task ChangeSecurityStampAsync(Guid userId)
    {
        // ConcurrencyStamp too: if another request read this login before us, its save is refused and can't bring the old stamp back.
        var newStamp = Guid.NewGuid().ToString();
        var newConcurrencyStamp = Guid.NewGuid().ToString();
        await _context.Users
            .Where(u => u.Id == userId)
            .ExecuteUpdateAsync(update => update
                .SetProperty(u => u.SecurityStamp, newStamp)
                .SetProperty(u => u.ConcurrencyStamp, newConcurrencyStamp));
    }
    #endregion

    #region My access
    public async Task<UserAccess?> GetAccessAsync(Guid userId, CancellationToken cancellationToken)
    {
        return await _context.Users
            .Where(u => u.Id == userId)
            .Select(u => new UserAccess(
                u.UserName!,
                u.Employee == null ? null : u.Employee.NameEn,   // the screens are in English for now
                _context.UserRoles
                    .Where(link => link.UserId == u.Id)
                    .Join(_context.Roles, link => link.RoleId, role => role.Id, (link, role) => role.Name!)
                    .OrderBy(name => name)
                    .ToList(),
                u.Employee == null || !u.Employee.IsActive
                    ? null
                    : new UserPlace(u.Employee.EmployeeId, u.Employee.PositionLevel, u.Employee.CompanyId, u.Employee.DepartmentId,
                        _context.TeamMembers.Any(m => m.EmployeeId == u.Employee.EmployeeId && m.ValidTo == null),
                        _context.WorkDomains.Any(w => w.OwnerDepartmentId == u.Employee.DepartmentId
                            && (u.Employee.PositionLevel == PositionLevel.Manager
                                || w.Staff.Any(s => s.EmployeeId == u.Employee.EmployeeId && s.Role == WorkDomainRole.Admin && s.ValidTo == null))))))
            .FirstOrDefaultAsync(cancellationToken);
    }
    #endregion

    #region The page Users and logins
    public async Task<PagedResult<UserResponse>> GetPageAsync(PagedQuery query, CancellationToken cancellationToken)
    {
        var users = _context.Users.AsQueryable();

        var disabledFrom = DisabledFrom();
        if (query.IsActive == true)
            users = users.Where(u => u.LockoutEnd == null || u.LockoutEnd <= disabledFrom);
        if (query.IsActive == false)
            users = users.Where(u => u.LockoutEnd > disabledFrom);

        var search = query.Search?.Trim();
        if (!string.IsNullOrEmpty(search))
            users = users.Where(u => u.UserName!.Contains(search) || u.Email!.Contains(search)
                || u.Employee!.NameEn.Contains(search) || u.Employee.NameAr!.Contains(search) || u.Employee.EmployeeCode.Contains(search)
                || u.Employee.Transfers.Any(t => t.OldEmployeeCode.Contains(search)));

        return await ToResponse(users.OrderBy(u => u.UserName).ThenBy(u => u.Id)).ToPageAsync(query, cancellationToken);
    }

    public async Task<UserResponse?> GetAsync(Guid userId, CancellationToken cancellationToken)
    {
        return await ToResponse(_context.Users.Where(u => u.Id == userId)).FirstOrDefaultAsync(cancellationToken);
    }

    // Identity has one column for both: LockoutEnd. 5 wrong passwords set it 5 minutes ahead, an admin who disables a login sets it to the far future.
    private DateTimeOffset DisabledFrom() => _timeProvider.GetUtcNow().AddYears(1);

    // The password hash and the stamps are not here, so they can never leave the server.
    private IQueryable<UserResponse> ToResponse(IQueryable<ApplicationUser> users)
    {
        var now = _timeProvider.GetUtcNow();
        var disabledFrom = DisabledFrom();

        return users.Select(u => new UserResponse
        {
            Id = u.Id,
            UserName = u.UserName!,
            Email = u.Email,
            Roles = _context.UserRoles
                .Where(link => link.UserId == u.Id)
                .Join(_context.Roles, link => link.RoleId, role => role.Id, (link, role) => role.Name!)
                .OrderBy(name => name)
                .ToList(),
            Status = u.LockoutEnd > disabledFrom ? LoginStatus.Disabled
                   : u.LockoutEnd > now ? LoginStatus.Locked
                   : LoginStatus.Active,
            MustChangePassword = u.MustChangePassword,
            EmployeeId = u.Employee == null ? null : u.Employee.EmployeeId,
            EmployeeCode = u.Employee == null ? null : u.Employee.EmployeeCode,
            EmployeeName = u.Employee == null ? null : u.Employee.NameEn
        });
    }
    #endregion

    #region Create
    public async Task<IReadOnlyList<string>> CreateAsync(ApplicationUser user, string password, AppRole role)
    {
        try
        {
            var result = await _userManager.CreateAsync(user, password);
            if (result.Errors.Any(e => e.Code == nameof(IdentityErrorDescriber.DuplicateUserName)))
                throw new ConflictException("Somebody already has this user name.");
            if (!result.Succeeded)
                return result.Errors.Select(e => e.Description).ToList();
        }
        catch (DbUpdateException exception) when (exception.IsDuplicate())
        {
            // Two admins at the same moment. The unique indexes let only one of them pass.
            throw new ConflictException("Somebody already has this user name or this email.");
        }

        await AddRoleAsync(user, role);
        return [];
    }

    public async Task AddRoleAsync(ApplicationUser user, AppRole role)
    {
        if (await _userManager.IsInRoleAsync(user, role.ToString()))
            return;

        var result = await _userManager.AddToRoleAsync(user, role.ToString());
        if (!result.Succeeded)
            throw new InvalidOperationException("The role was not added: " + string.Join(" ", result.Errors.Select(e => e.Description)));
    }
    #endregion

    #region Roles
    public async Task WaitForOtherAdminChangesAsync(CancellationToken cancellationToken)
    {
        // A lock with a name, not on a row, so sign-in and the other pages never wait for it. SQL Server opens it when the transaction ends.
        await _context.Database.ExecuteSqlAsync($"EXEC sp_getapplock @Resource = 'AdminChanges', @LockMode = 'Exclusive', @LockOwner = 'Transaction'", cancellationToken);
    }

    public async Task SetRolesAsync(Guid userId, IReadOnlyCollection<AppRole> roles, CancellationToken cancellationToken)
    {
        var names = roles.Select(role => role.ToString()).ToList();
        var newIds = await _context.Roles.Where(r => names.Contains(r.Name!)).Select(r => r.Id).ToListAsync(cancellationToken);
        var oldLinks = await _context.UserRoles.Where(link => link.UserId == userId).ToListAsync(cancellationToken);

        _context.UserRoles.RemoveRange(oldLinks.Where(link => !newIds.Contains(link.RoleId)));
        _context.UserRoles.AddRange(newIds
            .Where(id => oldLinks.All(link => link.RoleId != id))
            .Select(id => new IdentityUserRole<Guid> { UserId = userId, RoleId = id }));
        await _context.SaveChangesAsync(cancellationToken);
    }
    #endregion

    #region Disable and enable
    public async Task DisableAsync(Guid userId)
    {
        DateTimeOffset? never = DateTimeOffset.MaxValue;
        await _context.Users
            .Where(u => u.Id == userId)
            .ExecuteUpdateAsync(update => update.SetProperty(u => u.LockoutEnd, never));
    }

    public async Task EnableAsync(Guid userId)
    {
        await _context.Users
            .Where(u => u.Id == userId)
            .ExecuteUpdateAsync(update => update
                .SetProperty(u => u.LockoutEnd, (DateTimeOffset?)null)
                .SetProperty(u => u.AccessFailedCount, 0));
    }
    #endregion

    #region Change password
    public async Task<IReadOnlyList<string>> ChangePasswordAsync(ApplicationUser user, string currentPassword, string newPassword)
    {
        // Saved together with the new hash, in the same UPDATE.
        user.MustChangePassword = false;
        user.AccessFailedCount = 0;

        // Identity checks our password rules, makes the new hash and a new SecurityStamp, then saves.
        var result = await _userManager.ChangePasswordAsync(user, currentPassword, newPassword);
        return result.Errors.Select(e => e.Description).ToList();
    }
    #endregion

    #region Reset password
    public async Task<IReadOnlyList<string>> ResetPasswordAsync(ApplicationUser user, string newPassword)
    {
        user.MustChangePassword = true;   // the admin knows this password, so it is only for the next sign-in
        user.AccessFailedCount = 0;

        // Opens the lock of 5 wrong passwords. A disabled login stays disabled: its end is far in the future.
        if (user.LockoutEnd <= DisabledFrom())
            user.LockoutEnd = null;

        // Two steps, because Identity has no "replace". Each one also makes a new SecurityStamp, so the open access tokens stop.
        var removed = await _userManager.RemovePasswordAsync(user);
        if (!removed.Succeeded)
            throw new ConflictException("Somebody has just changed this login. Try again.");

        // Checks our password rules. If one fails, the caller cancels the transaction, and the old password is back.
        var added = await _userManager.AddPasswordAsync(user, newPassword);
        return added.Errors.Select(e => e.Description).ToList();
    }
    #endregion

    #region Who to tell
    public async Task<List<Guid>> GetIdsInRoleAsync(AppRole role, CancellationToken cancellationToken)
    {
        var disabledFrom = DisabledFrom();
        return await _context.Users
            .Where(u => u.LockoutEnd == null || u.LockoutEnd <= disabledFrom)
            .Where(u => _context.UserRoles.Any(link => link.UserId == u.Id
                && _context.Roles.Any(r => r.Id == link.RoleId && r.Name == role.ToString())))
            .Select(u => u.Id)
            .ToListAsync(cancellationToken);
    }

    public async Task<Dictionary<int, Guid>> GetIdsOfEmployeesAsync(IReadOnlyCollection<int> employeeIds, CancellationToken cancellationToken)
    {
        var disabledFrom = DisabledFrom();
        return await _context.Users
            .Where(u => u.LockoutEnd == null || u.LockoutEnd <= disabledFrom)
            .Where(u => u.Employee!.IsActive && employeeIds.Contains(u.Employee.EmployeeId))
            .Select(u => new { u.Employee!.EmployeeId, u.Id })   // in SQL. Without it EF Core reads the login only, and Employee is null
            .ToDictionaryAsync(row => row.EmployeeId, row => row.Id, cancellationToken);
    }

    public async Task<List<Guid>> GetIdsOfDepartmentLeadsAsync(int departmentId, CancellationToken cancellationToken)
    {
        var disabledFrom = DisabledFrom();
        return await _context.Users
            .Where(u => u.LockoutEnd == null || u.LockoutEnd <= disabledFrom)
            .Where(u => u.Employee!.IsActive && u.Employee.DepartmentId == departmentId
                && (u.Employee.PositionLevel == PositionLevel.Manager || u.Employee.PositionLevel == PositionLevel.Supervisor))
            .Select(u => u.Id)
            .ToListAsync(cancellationToken);
    }

    public async Task<List<Guid>> GetDepartmentManagersAsync(int departmentId, int? managerEmployeeId, CancellationToken cancellationToken)
    {
        var disabledFrom = DisabledFrom();
        return await _context.Users
            .Where(u => u.LockoutEnd == null || u.LockoutEnd <= disabledFrom)
            .Where(u => u.Employee!.IsActive && (u.Employee.EmployeeId == managerEmployeeId
                || _context.DepartmentRoles.Any(r => r.EmployeeId == u.Employee.EmployeeId && r.DepartmentId == departmentId
                    && r.ValidTo == null && (r.IsManager || r.IsSupervisor))))
            .Select(u => u.Id)
            .ToListAsync(cancellationToken);
    }
    #endregion

    #region What goes in the token
    public async Task<IList<string>> GetRolesAsync(ApplicationUser user)
    {
        return await _userManager.GetRolesAsync(user);
    }

    public async Task<int?> GetEmployeeIdAsync(Guid userId, CancellationToken cancellationToken)
    {
        // (int?) so that "no employee" is null, not 0.
        return await _context.Employees
            .Where(e => e.UserId == userId)
            .Select(e => (int?)e.EmployeeId)
            .FirstOrDefaultAsync(cancellationToken);
    }
    #endregion
}
