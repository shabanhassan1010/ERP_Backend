#region
using ErpSystem.API.Helper;
using ErpSystem.Application.Common.Models;
using ErpSystem.Application.Features.Teams.Commands;
using ErpSystem.Application.Features.Teams.DTOs;
using ErpSystem.Application.Features.Teams.Queries;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
#endregion

namespace ErpSystem.API.Controllers;

// No role here: what a person may do depends on their position in the department, and TeamAccess checks it. HR reads, the manager and the supervisors write.
[ApiController]
[Authorize]
[ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status403Forbidden)]
public class TeamsController : ControllerBase
{
    private readonly ISender _sender;

    public TeamsController(ISender sender)
    {
        _sender = sender;
    }

    #region Read
    [HttpGet(BaseRouter.TeamRouter.Base)]
    public async Task<ActionResult<ApiResponse<PagedResult<TeamResponse>>>> GetPage([FromQuery] GetTeamsQuery query, CancellationToken cancellationToken)
    {
        var page = await _sender.Send(query, cancellationToken);
        return Ok(new ApiResponse<PagedResult<TeamResponse>> { Data = page, Success = true });
    }

    [HttpGet(BaseRouter.TeamRouter.Id)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ApiResponse<TeamDetailsResponse>>> Get(int id, CancellationToken cancellationToken)
    {
        var team = await _sender.Send(new GetTeamQuery(id), cancellationToken);
        return Ok(new ApiResponse<TeamDetailsResponse> { Data = team, Success = true });
    }

    // For the list "add people".
    [HttpGet(BaseRouter.TeamRouter.PossibleMembers)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ApiResponse<List<PossibleMemberResponse>>>> GetPossibleMembers(int id, CancellationToken cancellationToken)
    {
        var people = await _sender.Send(new GetPossibleMembersQuery(id), cancellationToken);
        return Ok(new ApiResponse<List<PossibleMemberResponse>> { Data = people, Success = true });
    }
    #endregion

    #region A new team, step by step
    // 1. The team is not active yet.
    [HttpPost(BaseRouter.TeamRouter.Base)]
    [ProducesResponseType(typeof(ApiResponse<TeamDetailsResponse>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ApiResponse<TeamDetailsResponse>>> Create([FromBody] CreateTeamCommand command, CancellationToken cancellationToken)
    {
        var team = await _sender.Send(command, cancellationToken);
        return CreatedAtAction(nameof(Get), new { id = team.TeamId }, new ApiResponse<TeamDetailsResponse> { Data = team, Success = true, Message = "Team added." });
    }

    // 2. One person or more.
    [HttpPost(BaseRouter.TeamRouter.Members)]
    [ProducesResponseType(typeof(ApiResponse<TeamDetailsResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status422UnprocessableEntity)]
    public async Task<ActionResult<ApiResponse<TeamDetailsResponse>>> AddMembers(int id, [FromBody] AddTeamMembersCommand command, CancellationToken cancellationToken)
    {
        command.TeamId = id;
        var team = await _sender.Send(command, cancellationToken);
        return Ok(new ApiResponse<TeamDetailsResponse> { Data = team, Success = true, Message = "Members added." });
    }

    // 3. One of the members. Also later, to choose another one.
    [HttpPut(BaseRouter.TeamRouter.KeyPerson)]
    [ProducesResponseType(typeof(ApiResponse<TeamDetailsResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status422UnprocessableEntity)]
    public async Task<ActionResult<ApiResponse<TeamDetailsResponse>>> SetKeyPerson(int id, [FromBody] SetKeyPersonCommand command, CancellationToken cancellationToken)
    {
        command.TeamId = id;
        var team = await _sender.Send(command, cancellationToken);
        return Ok(new ApiResponse<TeamDetailsResponse> { Data = team, Success = true, Message = "Key Person saved." });
    }

    // 4. Refused without a Key Person.
    [HttpPost(BaseRouter.TeamRouter.Activate)]
    [ProducesResponseType(typeof(ApiResponse<TeamDetailsResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status422UnprocessableEntity)]
    public async Task<ActionResult<ApiResponse<TeamDetailsResponse>>> Activate(int id, CancellationToken cancellationToken)
    {
        var team = await _sender.Send(new ActivateTeamCommand(id), cancellationToken);
        return Ok(new ApiResponse<TeamDetailsResponse> { Data = team, Success = true, Message = "Team activated." });
    }
    #endregion

    #region Change a team
    // The name and the description.
    [HttpPut(BaseRouter.TeamRouter.Id)]
    [ProducesResponseType(typeof(ApiResponse<TeamDetailsResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ApiResponse<TeamDetailsResponse>>> Update(int id, [FromBody] UpdateTeamCommand command, CancellationToken cancellationToken)
    {
        command.TeamId = id;
        var team = await _sender.Send(command, cancellationToken);
        return Ok(new ApiResponse<TeamDetailsResponse> { Data = team, Success = true, Message = "Team saved." });
    }

    // The Key Person of an active team is refused: choose another one first.
    [HttpPost(BaseRouter.TeamRouter.RemoveMember)]
    [ProducesResponseType(typeof(ApiResponse<TeamDetailsResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status422UnprocessableEntity)]
    public async Task<ActionResult<ApiResponse<TeamDetailsResponse>>> RemoveMember(int id, int employeeId, CancellationToken cancellationToken)
    {
        var team = await _sender.Send(new RemoveTeamMemberCommand(id, employeeId), cancellationToken);
        return Ok(new ApiResponse<TeamDetailsResponse> { Data = team, Success = true, Message = "Member removed." });
    }

    // Everybody leaves the team. To use it again: steps 2 to 4 above.
    [HttpPost(BaseRouter.TeamRouter.Deactivate)]
    [ProducesResponseType(typeof(ApiResponse<TeamDetailsResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ApiResponse<TeamDetailsResponse>>> Deactivate(int id, [FromBody] DeactivateTeamCommand command, CancellationToken cancellationToken)
    {
        command.TeamId = id;
        var team = await _sender.Send(command, cancellationToken);
        return Ok(new ApiResponse<TeamDetailsResponse> { Data = team, Success = true, Message = "Team deactivated." });
    }
    #endregion
}
