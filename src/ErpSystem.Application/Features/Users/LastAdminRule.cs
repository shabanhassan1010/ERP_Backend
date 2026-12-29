using ErpSystem.Application.Interfaces;
using ErpSystem.Domain.Enums;
using ErpSystem.Domain.Exceptions;

namespace ErpSystem.Application.Features.Users;

// The system can never be left without a system admin who can sign in. For both ways to lose one: taking the role, and disabling the login.
public class LastAdminRule
{
    private readonly IUnitOfWork _unitOfWork;

    public LastAdminRule(IUnitOfWork unitOfWork)
    {
        _unitOfWork = unitOfWork;
    }

    // Call it inside a transaction, after WaitForOtherAdminChangesAsync. Otherwise two admins could remove each other at the same moment.
    public async Task CheckAnotherRemainsAsync(Guid userId, CancellationToken cancellationToken)
    {
        // Without the disabled logins: an admin who can't sign in can't help anybody.
        var admins = await _unitOfWork.Users.GetIdsInRoleAsync(AppRole.SystemAdmin, cancellationToken);
        if (admins.All(id => id == userId))
            throw new BusinessException("This is the last system admin. Give the role to somebody else first.");
    }
}
