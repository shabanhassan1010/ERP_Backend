using ErpSystem.Application.Common.Models;
using ErpSystem.Application.Features.Auth.DTOs;
using ErpSystem.Application.Features.Me.DTOs;
using ErpSystem.Application.Features.Users.DTOs;
using ErpSystem.Domain.Enums;
using ErpSystem.Domain.Identity;

namespace ErpSystem.Application.Interfaces.IRepository;

public interface IUserRepository
{
    // The page Users and logins
    Task<PagedResult<UserResponse>> GetPageAsync(PagedQuery query, CancellationToken cancellationToken);
    Task<UserResponse?> GetAsync(Guid userId, CancellationToken cancellationToken);

    Task<ApplicationUser?> FindByUserNameOrEmailAsync(string userNameOrEmail);
    Task<ApplicationUser?> FindByIdAsync(Guid userId);

    // Read at every request, so it brings three columns only. null = the login does not exist.
    Task<LoginState?> GetLoginStateAsync(Guid userId, CancellationToken cancellationToken);

    // The user can be null: the check then takes the same time and answers false.
    Task<bool> CheckPasswordAsync(ApplicationUser? user, string password);

    // The names and the roles, for GET /me/access. null = the login does not exist.
    Task<UserAccess?> GetAccessAsync(Guid userId, CancellationToken cancellationToken);

    // True = this was one wrong try too many, and the login is locked now.
    Task<bool> RecordWrongPasswordAsync(Guid userId);
    Task ClearWrongPasswordsAsync(Guid userId);

    // Saves the login, then its role: call it inside a transaction. The list has the password rules that failed; empty = created.
    Task<IReadOnlyList<string>> CreateAsync(ApplicationUser user, string password, AppRole role);

    // Adds a role next to the roles they have. Nothing happens if they have it already.
    Task AddRoleAsync(ApplicationUser user, AppRole role);

    // Call it first inside a transaction that can remove an admin. The next one waits here until this transaction ends.
    Task WaitForOtherAdminChangesAsync(CancellationToken cancellationToken);

    // After it the person has these roles and no others.
    Task SetRolesAsync(Guid userId, IReadOnlyCollection<AppRole> roles, CancellationToken cancellationToken);

    // Closes a login until an admin opens it. This does not end the open sessions.
    Task DisableAsync(Guid userId);

    // Opens it again, and also a login that was locked by 5 wrong passwords.
    Task EnableAsync(Guid userId);

    // Checks the password rules, then saves the new hash. The list has the rules that failed; empty = changed.
    Task<IReadOnlyList<string>> ChangePasswordAsync(ApplicationUser user, string currentPassword, string newPassword);

    // Without the old password: for the admin only. The person must change it at the next sign-in. Call it inside a transaction.
    // The list has the rules that failed; empty = changed.
    Task<IReadOnlyList<string>> ResetPasswordAsync(ApplicationUser user, string newPassword);

    // Every access token that was made before this moment stops working.
    Task ChangeSecurityStampAsync(Guid userId);

    // Everybody with this role, without the disabled logins.
    Task<List<Guid>> GetIdsInRoleAsync(AppRole role, CancellationToken cancellationToken);

    // Employee id and user id, only for those with a login that is not disabled.
    Task<Dictionary<int, Guid>> GetIdsOfEmployeesAsync(IReadOnlyCollection<int> employeeIds, CancellationToken cancellationToken);

    // The manager and every supervisor of a department, by their position today. Without the disabled logins.
    Task<List<Guid>> GetIdsOfDepartmentLeadsAsync(int departmentId, CancellationToken cancellationToken);

    // The managers and supervisors of a department today, and the person that the new employee reports to. Those without a login are not in the list.
    Task<List<Guid>> GetDepartmentManagersAsync(int departmentId, int? managerEmployeeId, CancellationToken cancellationToken);

    Task<IList<string>> GetRolesAsync(ApplicationUser user);
    Task<int?> GetEmployeeIdAsync(Guid userId, CancellationToken cancellationToken);   // null = a login without an employee
}
