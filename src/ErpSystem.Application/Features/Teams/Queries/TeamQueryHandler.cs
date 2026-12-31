#region
using ErpSystem.Application.Common.Models;
using ErpSystem.Application.Features.Teams.DTOs;
using ErpSystem.Application.Interfaces;
using ErpSystem.Domain.Exceptions;
using MediatR;
#endregion

namespace ErpSystem.Application.Features.Teams.Queries;

public class TeamQueryHandler :
    IRequestHandler<GetTeamsQuery, PagedResult<TeamResponse>>,
    IRequestHandler<GetTeamQuery, TeamDetailsResponse>,
    IRequestHandler<GetPossibleMembersQuery, List<PossibleMemberResponse>>
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly TeamAccess _access;

    public TeamQueryHandler(IUnitOfWork unitOfWork, TeamAccess access)
    {
        _unitOfWork = unitOfWork;
        _access = access;
    }

    public async Task<PagedResult<TeamResponse>> Handle(GetTeamsQuery request, CancellationToken cancellationToken)
    {
        var me = await _access.GetMeAsync(cancellationToken);
        if (!TeamAccess.LeadsADepartment(me) && me.Place?.IsInATeam != true)
            throw new ForbiddenException("You are not in a team.");

        // The manager and the supervisors see the teams of their department. A member sees only the teams they are in.
        int? onlyMemberId = TeamAccess.LeadsADepartment(me) ? null : me.Place!.EmployeeId;
        var page = await _unitOfWork.Teams.GetPageAsync(request, me.Place!.DepartmentId, onlyMemberId, cancellationToken);
        foreach (var team in page.Items)
            team.CanEdit = TeamAccess.CanEdit(me, team.DepartmentId);
        return page;
    }

    public async Task<TeamDetailsResponse> Handle(GetTeamQuery request, CancellationToken cancellationToken)
    {
        return await _access.GetTeamAsync(request.Id, cancellationToken);
    }

    public async Task<List<PossibleMemberResponse>> Handle(GetPossibleMembersQuery request, CancellationToken cancellationToken)
    {
        var team = await _access.GetTeamAsync(request.TeamId, cancellationToken);
        if (!team.CanEdit)
            throw new ForbiddenException("Only the manager and the supervisors of the department can change its teams.");
        return await _unitOfWork.Teams.GetPossibleMembersAsync(team.TeamId, team.DepartmentId, cancellationToken);
    }
}
