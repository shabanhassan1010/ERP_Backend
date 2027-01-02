#region
using ErpSystem.API.Helper;
using ErpSystem.Application.Common.Models;
using ErpSystem.Application.Features.WorkDomains.Commands;
using ErpSystem.Application.Features.WorkDomains.DTOs;
using ErpSystem.Application.Features.WorkDomains.Queries;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
#endregion

namespace ErpSystem.API.Controllers;

// The departments that offer a service. Only the system admin adds one and changes its switches.
// The rest depends on the position in the department, so WorkDomainAccess checks it.
[ApiController]
[Authorize]
[ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status403Forbidden)]
public class WorkDomainsController : ControllerBase
{
    private readonly ISender _sender;

    public WorkDomainsController(ISender sender)
    {
        _sender = sender;
    }

    #region Read
    [HttpGet(BaseRouter.WorkDomainRouter.Base)]
    public async Task<ActionResult<ApiResponse<List<WorkDomainResponse>>>> GetAll(CancellationToken cancellationToken)
    {
        var domains = await _sender.Send(new GetWorkDomainsQuery(), cancellationToken);
        return Ok(new ApiResponse<List<WorkDomainResponse>> { Data = domains, Success = true });
    }

    // With the people, and the list of what is still missing before it can open.
    [HttpGet(BaseRouter.WorkDomainRouter.Id)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ApiResponse<WorkDomainDetailsResponse>>> Get(int id, CancellationToken cancellationToken)
    {
        var domain = await _sender.Send(new GetWorkDomainQuery(id), cancellationToken);
        return Ok(new ApiResponse<WorkDomainDetailsResponse> { Data = domain, Success = true });
    }

    // For the list "choose a person".
    [HttpGet(BaseRouter.WorkDomainRouter.PossibleStaff)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ApiResponse<List<PossibleStaffResponse>>>> GetPossibleStaff(int id, CancellationToken cancellationToken)
    {
        var people = await _sender.Send(new GetPossibleStaffQuery(id), cancellationToken);
        return Ok(new ApiResponse<List<PossibleStaffResponse>> { Data = people, Success = true });
    }
    #endregion

    #region The department and its switches
    // The department starts closed.
    [HttpPost(BaseRouter.WorkDomainRouter.Base)]
    [Authorize(Roles = Roles.SystemAdmin)]
    [ProducesResponseType(typeof(ApiResponse<WorkDomainDetailsResponse>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status422UnprocessableEntity)]
    public async Task<ActionResult<ApiResponse<WorkDomainDetailsResponse>>> Create([FromBody] CreateWorkDomainCommand command, CancellationToken cancellationToken)
    {
        var domain = await _sender.Send(command, cancellationToken);
        return CreatedAtAction(nameof(Get), new { id = domain.WorkDomainId }, new ApiResponse<WorkDomainDetailsResponse> { Data = domain, Success = true, Message = "Department added. It is closed until its setup is complete." });
    }

    [HttpPut(BaseRouter.WorkDomainRouter.Id)]
    [Authorize(Roles = Roles.SystemAdmin)]
    [ProducesResponseType(typeof(ApiResponse<WorkDomainDetailsResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ApiResponse<WorkDomainDetailsResponse>>> Update(int id, [FromBody] UpdateWorkDomainCommand command, CancellationToken cancellationToken)
    {
        command.WorkDomainId = id;
        var domain = await _sender.Send(command, cancellationToken);
        return Ok(new ApiResponse<WorkDomainDetailsResponse> { Data = domain, Success = true, Message = "Settings saved." });
    }
    #endregion

    #region Setup admin, triage and viewer
    [HttpPost(BaseRouter.WorkDomainRouter.Staff)]
    [ProducesResponseType(typeof(ApiResponse<WorkDomainDetailsResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status422UnprocessableEntity)]
    public async Task<ActionResult<ApiResponse<WorkDomainDetailsResponse>>> AddStaff(int id, [FromBody] AddWorkDomainStaffCommand command, CancellationToken cancellationToken)
    {
        command.WorkDomainId = id;
        var domain = await _sender.Send(command, cancellationToken);
        return Ok(new ApiResponse<WorkDomainDetailsResponse> { Data = domain, Success = true, Message = "Role given." });
    }

    // The row stays as history.
    [HttpPost(BaseRouter.WorkDomainRouter.EndStaff)]
    [ProducesResponseType(typeof(ApiResponse<WorkDomainDetailsResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status422UnprocessableEntity)]
    public async Task<ActionResult<ApiResponse<WorkDomainDetailsResponse>>> EndStaff(int id, int staffId, CancellationToken cancellationToken)
    {
        var domain = await _sender.Send(new EndWorkDomainStaffCommand(id, staffId), cancellationToken);
        return Ok(new ApiResponse<WorkDomainDetailsResponse> { Data = domain, Success = true, Message = "Role ended." });
    }
    #endregion
}
