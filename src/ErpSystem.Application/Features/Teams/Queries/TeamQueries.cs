#region
using ErpSystem.Application.Common.Models;
using ErpSystem.Application.Features.Teams.DTOs;
using FluentValidation;
using MediatR;
#endregion

namespace ErpSystem.Application.Features.Teams.Queries;

// No department here: it is the one of the manager or the supervisor who asks.
public class GetTeamsQuery : PagedQuery, IRequest<PagedResult<TeamResponse>>;

public class GetTeamsQueryValidator : AbstractValidator<GetTeamsQuery>
{
    public GetTeamsQueryValidator() => Include(new PagedQueryValidator());
}

public record GetTeamQuery(int Id) : IRequest<TeamDetailsResponse>;

// Who can be added to this team? The active supervisors and employees of the department who are not in it yet.
public record GetPossibleMembersQuery(int TeamId) : IRequest<List<PossibleMemberResponse>>;
