#region
using ErpSystem.API.Helper;
using ErpSystem.Application.Common.Models;
using ErpSystem.Application.Features.Employees.ChangePosition;
using ErpSystem.Application.Features.Employees.Commands;
using ErpSystem.Application.Features.Employees.DTOs;
using ErpSystem.Application.Features.Employees.Leaving;
using ErpSystem.Application.Features.Employees.Queries;
using ErpSystem.Application.Features.Employees.Returning;
using ErpSystem.Application.Features.Employees.Transfer;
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

    #region Moving to another department
    // Transfer, step 1: who can this person report to there, and who stays behind? Nothing is saved.
    [HttpGet(BaseRouter.EmployeeRouter.Transfer)]
    [Authorize(Roles = Roles.HrAdmin)]
    [ProducesResponseType(typeof(ApiResponse<PositionChangeResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status422UnprocessableEntity)]
    public async Task<ActionResult<ApiResponse<PositionChangeResponse>>> GetTransfer(int id, [FromQuery] int departmentId, [FromQuery] int jobTitleId, CancellationToken cancellationToken)
    {
        var query = new GetTransferQuery { EmployeeId = id, DepartmentId = departmentId, JobTitleId = jobTitleId };
        return Ok(new ApiResponse<PositionChangeResponse> { Data = await _sender.Send(query, cancellationToken), Success = true });
    }

    // Transfer, step 2: save it. The person gets a new code, and the old one still finds them.
    [HttpPost(BaseRouter.EmployeeRouter.Transfer)]
    [Authorize(Roles = Roles.HrAdmin)]
    [ProducesResponseType(typeof(ApiResponse<EmployeeStatusResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status422UnprocessableEntity)]
    public async Task<ActionResult<ApiResponse<EmployeeStatusResponse>>> Transfer(int id, [FromBody] TransferEmployeeCommand command, CancellationToken cancellationToken)
    {
        command.EmployeeId = id;
        var data = await _sender.Send(command, cancellationToken);
        return Ok(new ApiResponse<EmployeeStatusResponse> { Data = data, Success = true, Message = "Employee moved." });
    }
    #endregion

    #region Leaving and coming back
    // Leaving, step 1: who is under this person, and where can they go? Nothing is saved.
    [HttpGet(BaseRouter.EmployeeRouter.Leaving)]
    [Authorize(Roles = Roles.HrAdmin)]
    [ProducesResponseType(typeof(ApiResponse<LeavingResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status422UnprocessableEntity)]
    public async Task<ActionResult<ApiResponse<LeavingResponse>>> GetLeaving(int id, CancellationToken cancellationToken)
    {
        var data = await _sender.Send(new GetLeavingQuery(id), cancellationToken);
        return Ok(new ApiResponse<LeavingResponse> { Data = data, Success = true });
    }

    // Leaving, step 2: save it. The login is closed at the same moment.
    [HttpPost(BaseRouter.EmployeeRouter.Deactivate)]
    [Authorize(Roles = Roles.HrAdmin)]
    [ProducesResponseType(typeof(ApiResponse<EmployeeStatusResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status422UnprocessableEntity)]
    public async Task<ActionResult<ApiResponse<EmployeeStatusResponse>>> Deactivate(int id, [FromBody] DeactivateEmployeeCommand command, CancellationToken cancellationToken)
    {
        command.EmployeeId = id;
        var data = await _sender.Send(command, cancellationToken);
        return Ok(new ApiResponse<EmployeeStatusResponse> { Data = data, Success = true, Message = "Employee deactivated." });
    }

    // Coming back, step 1: who can this person report to? Nothing is saved.
    [HttpGet(BaseRouter.EmployeeRouter.Returning)]
    [Authorize(Roles = Roles.HrAdmin)]
    [ProducesResponseType(typeof(ApiResponse<ReturningResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status422UnprocessableEntity)]
    public async Task<ActionResult<ApiResponse<ReturningResponse>>> GetReturning(int id, CancellationToken cancellationToken)
    {
        var data = await _sender.Send(new GetReturningQuery(id), cancellationToken);
        return Ok(new ApiResponse<ReturningResponse> { Data = data, Success = true });
    }

    // Coming back, step 2: save it. The login stays disabled until the system admin opens it.
    [HttpPost(BaseRouter.EmployeeRouter.Activate)]
    [Authorize(Roles = Roles.HrAdmin)]
    [ProducesResponseType(typeof(ApiResponse<EmployeeStatusResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status422UnprocessableEntity)]
    public async Task<ActionResult<ApiResponse<EmployeeStatusResponse>>> Activate(int id, [FromBody] ActivateEmployeeCommand command, CancellationToken cancellationToken)
    {
        command.EmployeeId = id;
        var data = await _sender.Send(command, cancellationToken);
        return Ok(new ApiResponse<EmployeeStatusResponse> { Data = data, Success = true, Message = "Employee activated." });
    }
    #endregion
}
