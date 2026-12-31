#region
using System.Text.Json;
using ErpSystem.Application.Common;
using ErpSystem.Application.Features.Notifications;
using ErpSystem.Application.Features.Teams.DTOs;
using ErpSystem.Application.Interfaces;
using ErpSystem.Domain.Enums;
using ErpSystem.Domain.Exceptions;
using ErpSystem.Domain.Models.Teams;
using MediatR;
#endregion

namespace ErpSystem.Application.Features.Teams.Commands;

// The steps of a new team: create it (not active yet), add people, choose the Key Person, activate it.
// A deactivated team is empty. To use it again: the same steps from "add people" on.
public class TeamCommandHandler :
    IRequestHandler<CreateTeamCommand, TeamDetailsResponse>,
    IRequestHandler<UpdateTeamCommand, TeamDetailsResponse>,
    IRequestHandler<AddTeamMembersCommand, TeamDetailsResponse>,
    IRequestHandler<RemoveTeamMemberCommand, TeamDetailsResponse>,
    IRequestHandler<SetKeyPersonCommand, TeamDetailsResponse>,
    IRequestHandler<ActivateTeamCommand, TeamDetailsResponse>,
    IRequestHandler<DeactivateTeamCommand, TeamDetailsResponse>
{
    #region Constructor
    private readonly IUnitOfWork _unitOfWork;
    private readonly TeamAccess _access;
    private readonly Notifier _notifier;
    private readonly ICurrentUser _currentUser;
    private readonly TimeProvider _timeProvider;

    public TeamCommandHandler(IUnitOfWork unitOfWork, TeamAccess access, Notifier notifier, ICurrentUser currentUser, TimeProvider timeProvider)
    {
        _unitOfWork = unitOfWork;
        _access = access;
        _notifier = notifier;
        _currentUser = currentUser;
        _timeProvider = timeProvider;
    }
    #endregion

    #region Create and update
    public async Task<TeamDetailsResponse> Handle(CreateTeamCommand request, CancellationToken cancellationToken)
    {
        var me = await _access.GetMeAsync(cancellationToken);
        if (!TeamAccess.LeadsADepartment(me))
            throw new ForbiddenException("Only the manager and the supervisors of a department can make a team.");

        var team = new Team
        {
            DepartmentId = me.Place!.DepartmentId,
            NameEn = request.NameEn.Trim(),
            NameAr = request.NameAr.TrimToNull(),
            Description = request.Description.TrimToNull()
        };
        await CheckNameIsFreeAsync(team, cancellationToken);

        AddEvent(team, TeamEventTypes.Created);
        _unitOfWork.Teams.Add(team);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return await _access.GetTeamAsync(team.TeamId, cancellationToken);
    }

    public async Task<TeamDetailsResponse> Handle(UpdateTeamCommand request, CancellationToken cancellationToken)
    {
        await _unitOfWork.ExecuteInTransactionAsync(async () =>
        {
            var team = await _access.FindToChangeAsync(request.TeamId, cancellationToken);
            RowVersionCheck.ThrowIfChanged(team.RowVersion, request.RowVersion);

            var oldName = team.NameEn;
            team.NameEn = request.NameEn.Trim();
            team.NameAr = request.NameAr.TrimToNull();
            team.Description = request.Description.TrimToNull();
            if (team.NameEn != oldName)
            {
                await CheckNameIsFreeAsync(team, cancellationToken);
                AddEvent(team, TeamEventTypes.Renamed, new { from = oldName, to = team.NameEn });
            }
            await _unitOfWork.SaveChangesAsync(cancellationToken);
        }, cancellationToken);

        return await _access.GetTeamAsync(request.TeamId, cancellationToken);
    }
    #endregion

    #region Members
    public async Task<TeamDetailsResponse> Handle(AddTeamMembersCommand request, CancellationToken cancellationToken)
    {
        await _unitOfWork.ExecuteInTransactionAsync(async () =>
        {
            var team = await _access.FindToChangeAsync(request.TeamId, cancellationToken);

            // The rule of the list on the screen is also the rule of the save.
            var possible = await _unitOfWork.Teams.GetPossibleMembersAsync(team.TeamId, team.DepartmentId, cancellationToken);
            if (request.EmployeeIds.Any(id => team.Members.Any(m => m.EmployeeId == id)))
                throw new ConflictException("One of these people is in the team already. Open the team again.");
            if (request.EmployeeIds.Any(id => possible.All(p => p.EmployeeId != id)))
                throw new BusinessException("A member must be an active employee or supervisor of the same department. The manager can't be in a team.");

            var now = Now();
            foreach (var employeeId in request.EmployeeIds)
                team.Members.Add(NewRow(employeeId, TeamRoleCode.Member, now));
            await _unitOfWork.SaveChangesAsync(cancellationToken);

            await _notifier.TeamMembersAddedAsync(team, request.EmployeeIds, cancellationToken);
        }, cancellationToken);

        return await _access.GetTeamAsync(request.TeamId, cancellationToken);
    }

    // The person stays in the department, and only leaves this team.
    public async Task<TeamDetailsResponse> Handle(RemoveTeamMemberCommand request, CancellationToken cancellationToken)
    {
        await _unitOfWork.ExecuteInTransactionAsync(async () =>
        {
            var team = await _access.FindToChangeAsync(request.TeamId, cancellationToken);
            var member = team.Members.FirstOrDefault(m => m.EmployeeId == request.EmployeeId)
                ?? throw new ConflictException("This person is not in the team any more. Open the team again.");
            if (team.IsActive && member.Role == TeamRoleCode.KeyPerson)
                throw new BusinessException("This person is the Key Person of the team. Choose another Key Person first.");

            member.End(Now(), _currentUser.EmployeeId, MembershipEndReason.Removed);
            await _unitOfWork.SaveChangesAsync(cancellationToken);

            await _notifier.TeamMemberRemovedAsync(team, member.EmployeeId, cancellationToken);
        }, cancellationToken);

        return await _access.GetTeamAsync(request.TeamId, cancellationToken);
    }

    public async Task<TeamDetailsResponse> Handle(SetKeyPersonCommand request, CancellationToken cancellationToken)
    {
        await _unitOfWork.ExecuteInTransactionAsync(async () =>
        {
            var team = await _access.FindToChangeAsync(request.TeamId, cancellationToken);
            var chosen = team.Members.FirstOrDefault(m => m.EmployeeId == request.EmployeeId)
                ?? throw new BusinessException("The Key Person must be a member of the team. Add this person first.");
            var old = team.Members.FirstOrDefault(m => m.Role == TeamRoleCode.KeyPerson);
            if (old == chosen)
                return;   // nothing to do

            // A new role is a new row, so the table remembers who was the Key Person, and when. The old one stays in the team as a member.
            var now = Now();
            chosen.End(now, _currentUser.EmployeeId, MembershipEndReason.RoleChanged);
            old?.End(now, _currentUser.EmployeeId, MembershipEndReason.RoleChanged);
            await _unitOfWork.SaveChangesAsync(cancellationToken);   // first, because the database accepts one current row for each person, and one Key Person

            team.Members.Add(NewRow(chosen.EmployeeId, TeamRoleCode.KeyPerson, now, chosen.CanAssign));
            if (old is not null)
                team.Members.Add(NewRow(old.EmployeeId, TeamRoleCode.Member, now, old.CanAssign));
            AddEvent(team, TeamEventTypes.KeyPersonChanged, new { fromEmployeeId = old?.EmployeeId, toEmployeeId = chosen.EmployeeId });
            await _unitOfWork.SaveChangesAsync(cancellationToken);

            await _notifier.KeyPersonChangedAsync(team, chosen.EmployeeId, old?.EmployeeId, cancellationToken);
        }, cancellationToken);

        return await _access.GetTeamAsync(request.TeamId, cancellationToken);
    }
    #endregion

    #region Activate and deactivate
    public async Task<TeamDetailsResponse> Handle(ActivateTeamCommand request, CancellationToken cancellationToken)
    {
        await _unitOfWork.ExecuteInTransactionAsync(async () =>
        {
            var team = await _access.FindToChangeAsync(request.TeamId, cancellationToken);
            if (team.IsActive)
                return;   // nothing to do

            if (team.Members.All(m => m.Role != TeamRoleCode.KeyPerson))
                throw new BusinessException("Choose the Key Person first. They get the tickets of the team and give them out.");
            await CheckNameIsFreeAsync(team, cancellationToken);

            team.IsActive = true;
            team.DeactivatedAt = null;   // when and why it was deactivated stays in TEAM_EVENT
            team.DeactivatedBy = null;
            team.DeactivationReason = null;
            AddEvent(team, TeamEventTypes.Activated);
            await _unitOfWork.SaveChangesAsync(cancellationToken);
        }, cancellationToken);

        return await _access.GetTeamAsync(request.TeamId, cancellationToken);
    }

    // Nothing is deleted. The people leave the team, and they don't come back by themselves when it is activated again.
    // TODO with the tickets: refuse it while the team has open tickets, or while new tickets are still sent to it.
    public async Task<TeamDetailsResponse> Handle(DeactivateTeamCommand request, CancellationToken cancellationToken)
    {
        await _unitOfWork.ExecuteInTransactionAsync(async () =>
        {
            var team = await _access.FindToChangeAsync(request.TeamId, cancellationToken);
            if (!team.IsActive)
                throw new ConflictException("This team is not active. Open the team again.");   // not silent, because the reason would get lost

            var now = Now();
            var members = team.Members.ToList();
            foreach (var member in members)
                member.End(now, _currentUser.EmployeeId, MembershipEndReason.TeamDeactivated);

            team.IsActive = false;
            team.DeactivatedAt = now;
            team.DeactivatedBy = _currentUser.EmployeeId;
            team.DeactivationReason = request.Reason.Trim();
            AddEvent(team, TeamEventTypes.Deactivated, new { reason = team.DeactivationReason });
            await _unitOfWork.SaveChangesAsync(cancellationToken);

            await _notifier.TeamDeactivatedAsync(team, members.Select(m => m.EmployeeId).ToList(), cancellationToken);
        }, cancellationToken);

        return await _access.GetTeamAsync(request.TeamId, cancellationToken);
    }
    #endregion

    #region Private Methods
    private DateTime Now() => _timeProvider.GetUtcNow().UtcDateTime;

    private async Task CheckNameIsFreeAsync(Team team, CancellationToken cancellationToken)
    {
        if (await _unitOfWork.Teams.ActiveNameExistsAsync(team.DepartmentId, team.NameEn, exceptId: team.TeamId, cancellationToken))
            throw new ConflictException($"This department already has an active team with the name {team.NameEn}.");
    }

    private TeamMember NewRow(int employeeId, TeamRoleCode role, DateTime from, bool canAssign = false)
    {
        return new TeamMember { EmployeeId = employeeId, Role = role, CanAssign = canAssign, ValidFrom = from, AddedBy = _currentUser.EmployeeId };
    }

    private void AddEvent(Team team, string type, object? data = null)
    {
        team.Events.Add(new TeamEvent
        {
            EventType = type,
            ActorEmployeeId = _currentUser.EmployeeId,
            OccurredAt = Now(),
            DataJson = data is null ? null : JsonSerializer.Serialize(data)
        });
    }
    #endregion
}
