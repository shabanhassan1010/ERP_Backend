#region
using ErpSystem.Application.Features.Me.DTOs;
using ErpSystem.Application.Features.Teams.DTOs;
using ErpSystem.Application.Interfaces;
using ErpSystem.Domain.Enums;
using ErpSystem.Domain.Exceptions;
using ErpSystem.Domain.Models.Teams;
#endregion

namespace ErpSystem.Application.Features.Teams;

// Who may see and change the teams. [Authorize] can't do it, because the position is not in the token: it is read from HR_EMPLOYEE at every request.
public class TeamAccess
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly ICurrentUser _currentUser;

    public TeamAccess(IUnitOfWork unitOfWork, ICurrentUser currentUser)
    {
        _unitOfWork = unitOfWork;
        _currentUser = currentUser;
    }

    #region The rules
    public static bool SeesEveryTeam(UserAccess me) => me.Roles.Contains(nameof(AppRole.HrAdmin));

    public static bool LeadsADepartment(UserAccess me) => me.Place?.PositionLevel is PositionLevel.Manager or PositionLevel.Supervisor;

    // HR only looks. The teams belong to the manager and the supervisors of the department.
    public static bool CanEdit(UserAccess me, int departmentId) => LeadsADepartment(me) && me.Place!.DepartmentId == departmentId;
    #endregion

    public async Task<UserAccess> GetMeAsync(CancellationToken cancellationToken)
    {
        return await _unitOfWork.Users.GetAccessAsync(_currentUser.UserId, cancellationToken)
            ?? throw new AuthenticationFailedException("Your session has ended. Sign in again.");
    }

    public async Task<TeamDetailsResponse> GetTeamAsync(int teamId, CancellationToken cancellationToken)
    {
        var me = await GetMeAsync(cancellationToken);
        var team = await _unitOfWork.Teams.GetAsync(teamId, cancellationToken);

        // The same answer for "not yours" and "not there", so nobody can find out which teams other departments have.
        if (team is null || !(SeesEveryTeam(me) || CanEdit(me, team.DepartmentId)))
            throw new NotFoundException("This team does not exist.");

        team.CanEdit = CanEdit(me, team.DepartmentId);
        if (!team.CanEdit)
            team.DeactivationReason = null;   // HR sees that the team was closed, but not why
        return team;
    }

    // Call it first inside a transaction that changes a team. It locks the department, so nobody moves to another department while we add them here.
    public async Task<Team> FindToChangeAsync(int teamId, CancellationToken cancellationToken)
    {
        var departmentId = (await GetTeamAsync(teamId, cancellationToken)).DepartmentId;   // a team never moves to another department
        await _unitOfWork.Departments.LockAsync(departmentId, cancellationToken);

        // After the lock, because the manager may have moved while we waited.
        if (!CanEdit(await GetMeAsync(cancellationToken), departmentId))
            throw new ForbiddenException("Only the manager and the supervisors of the department can change its teams.");
        return (await _unitOfWork.Teams.FindAsync(teamId, cancellationToken))!;
    }
}
