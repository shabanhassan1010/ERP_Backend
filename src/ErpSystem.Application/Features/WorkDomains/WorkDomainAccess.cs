#region
using ErpSystem.Application.Features.Me.DTOs;
using ErpSystem.Application.Features.WorkDomains.DTOs;
using ErpSystem.Application.Interfaces;
using ErpSystem.Domain.Enums;
using ErpSystem.Domain.Exceptions;
#endregion

namespace ErpSystem.Application.Features.WorkDomains;

// Who may see and change a department that offers a service. The system admin: all of them. The manager and the setup admin: their own.
public class WorkDomainAccess
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly ICurrentUser _currentUser;

    public WorkDomainAccess(IUnitOfWork unitOfWork, ICurrentUser currentUser)
    {
        _unitOfWork = unitOfWork;
        _currentUser = currentUser;
    }

    #region The rules
    public static bool IsSystemAdmin(UserAccess me) => me.Roles.Contains(nameof(AppRole.SystemAdmin));

    // HasWorkDomain = the manager or the setup admin of a department that offers a service. Both work in that department.
    private static bool CanSee(UserAccess me, int departmentId) =>
        IsSystemAdmin(me) || (me.Place is { HasWorkDomain: true } && me.Place.DepartmentId == departmentId);

    private static bool CanEditStaff(UserAccess me, int departmentId) =>
        IsSystemAdmin(me) || (me.Place?.PositionLevel == PositionLevel.Manager && me.Place.DepartmentId == departmentId);
    #endregion

    public async Task<UserAccess> GetMeAsync(CancellationToken cancellationToken)
    {
        return await _unitOfWork.Users.GetAccessAsync(_currentUser.UserId, cancellationToken)
            ?? throw new AuthenticationFailedException("Your session has ended. Sign in again.");
    }

    public async Task<WorkDomainDetailsResponse> GetAsync(int id, CancellationToken cancellationToken)
    {
        var me = await GetMeAsync(cancellationToken);
        var domain = await _unitOfWork.WorkDomains.GetAsync(id, cancellationToken);
        if (domain is null || !CanSee(me, domain.DepartmentId))
            throw new NotFoundException("This department does not exist here.");   // the same answer for "not yours"

        domain.Checklist = SetupChecklist.Make(await _unitOfWork.WorkDomains.GetSetupAsync(id, cancellationToken), domain.TicketsEnabled);
        domain.CanEdit = IsSystemAdmin(me);
        domain.CanEditStaff = CanEditStaff(me, domain.DepartmentId);
        return domain;
    }

    // Call it first inside a transaction that changes the staff. The lock keeps people from moving to another department while we name them here.
    public async Task<WorkDomainDetailsResponse> LockToEditStaffAsync(int id, CancellationToken cancellationToken)
    {
        var departmentId = (await GetAsync(id, cancellationToken)).DepartmentId;   // it never belongs to another department
        await _unitOfWork.Departments.LockAsync(departmentId, cancellationToken);

        // Read again after the lock, because the manager may have moved while we waited.
        var domain = await GetAsync(id, cancellationToken);
        if (!domain.CanEditStaff)
            throw new ForbiddenException("Only the manager of the department and the system admin can name these people.");
        return domain;
    }
}
