#region
using ErpSystem.API.Helper;
using ErpSystem.Application.Common.Models;
using ErpSystem.Application.Features.Employees.ChangePosition;
using ErpSystem.Application.Features.Employees.Commands;
using ErpSystem.Application.Features.Employees.DTOs;
using ErpSystem.Application.Features.Employees.Queries;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
#endregion

namespace ErpSystem.API.Controllers;

// HR and the system admin read. Only HR writes: an endpoint with its own [Authorize] needs both.
[ApiController]
[Authorize(Roles = Roles.HrOrSystemAdmin)]
[ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status403Forbidden)]
public class EmployeesController : ControllerBase
{
    private readonly ISender _sender;

    public EmployeesController(ISender sender)
    {
        _sender = sender;
    }

    #region Read
    [HttpGet(BaseRouter.EmployeeRouter.Base)]
    public async Task<ActionResult<ApiResponse<PagedResult<EmployeeResponse>>>> GetPage([FromQuery] GetEmployeesQuery query, CancellationToken cancellationToken)
    {
        var page = await _sender.Send(query, cancellationToken);
        return Ok(new ApiResponse<PagedResult<EmployeeResponse>> { Data = page, Success = true });
    }

    [HttpGet(BaseRouter.EmployeeRouter.Id)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ApiResponse<EmployeeResponse>>> Get(int id, CancellationToken cancellationToken)
    {
        var employee = await _sender.Send(new GetEmployeeQuery(id), cancellationToken);
        return Ok(new ApiResponse<EmployeeResponse> { Data = employee, Success = true });
    }

    // Who can a person with this job title, in this department, report to? Empty for an owner.
    [HttpGet(BaseRouter.EmployeeRouter.PossibleManagers)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status422UnprocessableEntity)]
    public async Task<ActionResult<ApiResponse<List<PossibleManagerResponse>>>> GetPossibleManagers([FromQuery] GetPossibleManagersQuery query, CancellationToken cancellationToken)
    {
        var people = await _sender.Send(query, cancellationToken);
        return Ok(new ApiResponse<List<PossibleManagerResponse>> { Data = people, Success = true });
    }
    #endregion

    #region Write
    [HttpPost(BaseRouter.EmployeeRouter.Base)]
    [Authorize(Roles = Roles.HrAdmin)]
    [ProducesResponseType(typeof(ApiResponse<CreateEmployeeResponse>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status422UnprocessableEntity)]
    public async Task<ActionResult<ApiResponse<CreateEmployeeResponse>>> Create([FromBody] CreateEmployeeCommand command, CancellationToken cancellationToken)
    {
        var created = await _sender.Send(command, cancellationToken);
        return CreatedAtAction(nameof(Get), new { id = created.Employee.EmployeeId },
            new ApiResponse<CreateEmployeeResponse> { Data = created, Success = true, Message = "Employee added." });
    }

    [HttpPut(BaseRouter.EmployeeRouter.Id)]
    [Authorize(Roles = Roles.HrAdmin)]
    [ProducesResponseType(typeof(ApiResponse<EmployeeResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status422UnprocessableEntity)]
    public async Task<ActionResult<ApiResponse<EmployeeResponse>>> Update(int id, [FromBody] UpdateEmployeeCommand command, CancellationToken cancellationToken)
    {
        command.Id = id;
        var employee = await _sender.Send(command, cancellationToken);
        return Ok(new ApiResponse<EmployeeResponse> { Data = employee, Success = true, Message = "Employee saved." });
    }

    // Promotion, step 1: what happens if this person gets this job title? Nothing is saved. HR only, because it is part of the change.
    [HttpGet(BaseRouter.EmployeeRouter.PositionChange)]
    [Authorize(Roles = Roles.HrAdmin)]
    [ProducesResponseType(typeof(ApiResponse<PositionChangeResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status422UnprocessableEntity)]
    public async Task<ActionResult<ApiResponse<PositionChangeResponse>>> GetPositionChange(int id, [FromQuery] int jobTitleId, CancellationToken cancellationToken)
    {
        var change = await _sender.Send(new GetPositionChangeQuery(id, jobTitleId), cancellationToken);
        return Ok(new ApiResponse<PositionChangeResponse> { Data = change, Success = true });
    }

    // Promotion, step 2: save it.
    [HttpPut(BaseRouter.EmployeeRouter.Position)]
    [Authorize(Roles = Roles.HrAdmin)]
    [ProducesResponseType(typeof(ApiResponse<ChangePositionResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status422UnprocessableEntity)]
    public async Task<ActionResult<ApiResponse<ChangePositionResponse>>> ChangePosition(int id, [FromBody] ChangePositionCommand command, CancellationToken cancellationToken)
    {
        command.EmployeeId = id;
        var changed = await _sender.Send(command, cancellationToken);
        return Ok(new ApiResponse<ChangePositionResponse> { Data = changed, Success = true, Message = "Position changed." });
    }
    #endregion
}
