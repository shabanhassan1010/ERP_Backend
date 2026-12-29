#region
using ErpSystem.Application.Features.Users.DTOs;
using ErpSystem.Application.Interfaces;
using ErpSystem.Domain.Enums;
using ErpSystem.Domain.Exceptions;
using MediatR;
using Microsoft.Extensions.Logging;
#endregion

namespace ErpSystem.Application.Features.Users.ChangeRoles;

public class ChangeRolesCommandHandler : IRequestHandler<ChangeRolesCommand, UserResponse>
{
    #region Fields
    private readonly IUnitOfWork _unitOfWork;
    private readonly ICurrentUser _currentUser;
    private readonly ILogger<ChangeRolesCommandHandler> _logger;
    #endregion

    #region Constructor
    public ChangeRolesCommandHandler(IUnitOfWork unitOfWork, ICurrentUser currentUser, ILogger<ChangeRolesCommandHandler> logger)
    {
        _unitOfWork = unitOfWork;
        _currentUser = currentUser;
        _logger = logger;
    }
    #endregion

    public async Task<UserResponse> Handle(ChangeRolesCommand request, CancellationToken cancellationToken)
    {
        var newRoles = request.Roles.Distinct().ToList();

        // Everything is inside the transaction: if one step fails, the person keeps the old roles.
        await _unitOfWork.ExecuteInTransactionAsync(async () =>
        {
            // 1. One role change at a time. So two admins can't remove each other at the same moment and leave the system without an admin.
            await _unitOfWork.Users.WaitForOtherRoleChangesAsync(cancellationToken);

            var user = await _unitOfWork.Users.GetAsync(request.UserId, cancellationToken)
                ?? throw new NotFoundException("This login does not exist.");
            if (newRoles.Select(role => role.ToString()).ToHashSet().SetEquals(user.Roles))
                return;   // nothing changes, so nobody's token has to stop

            // 2. The rules.
            CheckEmployeeRole(user, newRoles);
            await CheckAnAdminRemainsAsync(user, newRoles, cancellationToken);

            // 3. The new roles, and a new stamp. The open access token still has the old roles, so it must stop now, not after 15 minutes.
            // The refresh tokens stay: the screen gets a new token by itself, and the person does not sign in again.
            await _unitOfWork.Users.SetRolesAsync(user.Id, newRoles, cancellationToken);
            await _unitOfWork.Users.ChangeSecurityStampAsync(user.Id);

            _logger.LogInformation("Login {AdminId} changes the roles of login {UserId} from {OldRoles} to {NewRoles}.",
                _currentUser.UserId, user.Id, user.Roles, newRoles);
        }, cancellationToken);

        return (await _unitOfWork.Users.GetAsync(request.UserId, cancellationToken))!;
    }

    #region Private Methods
    // The role Employee and the employee record always come together.
    private static void CheckEmployeeRole(UserResponse user, List<AppRole> newRoles)
    {
        var hasRole = newRoles.Contains(AppRole.Employee);

        if (user.EmployeeId is not null && !hasRole)
            throw new BusinessException("This person is an employee, so the role Employee must stay.");
        if (user.EmployeeId is null && hasRole)
            throw new BusinessException("This login has no employee. Link it to an employee first, and the role Employee comes by itself.");
    }

    private async Task CheckAnAdminRemainsAsync(UserResponse user, List<AppRole> newRoles, CancellationToken cancellationToken)
    {
        var losesAdmin = user.Roles.Contains(nameof(AppRole.SystemAdmin)) && !newRoles.Contains(AppRole.SystemAdmin);
        if (!losesAdmin)
            return;

        // Without the disabled logins: an admin who can't sign in can't help anybody.
        var admins = await _unitOfWork.Users.GetIdsInRoleAsync(AppRole.SystemAdmin, cancellationToken);
        if (admins.All(id => id == user.Id))
            throw new BusinessException("This is the last system admin. Give the role to somebody else first.");
    }
    #endregion
}
