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
        if (!TeamAccess.SeesEveryTeam(me) && !TeamAccess.LeadsADepartment(me))
            throw new ForbiddenException("Only HR, and the manager and supervisors of a department, can see the teams.");

        // HR sees every department. A manager or a supervisor sees only their own.
        int? onlyDepartmentId = TeamAccess.SeesEveryTeam(me) ? null : me.Place!.DepartmentId;
        var page = await _unitOfWork.Teams.GetPageAsync(request, request.DepartmentId, onlyDepartmentId, cancellationToken);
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
        return await _unitOfWork.Teams.GetPossibleMembersAsync(team.TeamId, team.DepartmentId, cancellationToken);
    }
}
