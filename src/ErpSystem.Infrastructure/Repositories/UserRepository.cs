#region
using ErpSystem.Application.Features.Auth.DTOs;
using ErpSystem.Application.Features.Me.DTOs;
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
        return await _context.Users
            .Where(u => u.Id == userId)
            .Select(u => new LoginState(u.SecurityStamp, u.MustChangePassword))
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
                    .ToList()))
            .FirstOrDefaultAsync(cancellationToken);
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

        var roleResult = await _userManager.AddToRoleAsync(user, role.ToString());
        if (!roleResult.Succeeded)
            throw new InvalidOperationException("The role was not added: " + string.Join(" ", roleResult.Errors.Select(e => e.Description)));

        return [];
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
