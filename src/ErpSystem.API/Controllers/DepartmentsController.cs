#region
using ErpSystem.API.Helper;
using ErpSystem.Application.Common.Models;
using ErpSystem.Application.Features.Departments.Commands;
using ErpSystem.Application.Features.Departments.DTOs;
using ErpSystem.Application.Features.Departments.Queries;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
#endregion

namespace ErpSystem.API.Controllers;

// HR and the system admin read. Only HR writes: an endpoint with its own [Authorize] needs both.
[ApiController]
[Authorize(Roles = Roles.HrOrSystemAdmin)]
[ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status403Forbidden)]
public class DepartmentsController : ControllerBase
{
    private readonly ISender _sender;

    public DepartmentsController(ISender sender)
    {
        _sender = sender;
    }

    #region Read
    [HttpGet(BaseRouter.DepartmentRouter.Base)]
    public async Task<ActionResult<ApiResponse<PagedResult<DepartmentResponse>>>> GetPage([FromQuery] GetDepartmentsQuery query, CancellationToken cancellationToken)
    {
        var page = await _sender.Send(query, cancellationToken);
        return Ok(new ApiResponse<PagedResult<DepartmentResponse>> { Data = page, Success = true });
    }

    [HttpGet(BaseRouter.DepartmentRouter.Id)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ApiResponse<DepartmentResponse>>> Get(int id, CancellationToken cancellationToken)
    {
        var department = await _sender.Send(new GetDepartmentQuery(id), cancellationToken);
        return Ok(new ApiResponse<DepartmentResponse> { Data = department, Success = true });
    }
    #endregion

    #region Write
    [HttpPost(BaseRouter.DepartmentRouter.Base)]
    [Authorize(Roles = Roles.HrAdmin)]
    [ProducesResponseType(typeof(ApiResponse<DepartmentResponse>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status422UnprocessableEntity)]
    public async Task<ActionResult<ApiResponse<DepartmentResponse>>> Create([FromBody] CreateDepartmentCommand command, CancellationToken cancellationToken)
    {
        var department = await _sender.Send(command, cancellationToken);
        return CreatedAtAction(nameof(Get), new { id = department.DepartmentId }, new ApiResponse<DepartmentResponse> { Data = department, Success = true, Message = "Department added." });
    }

    [HttpPut(BaseRouter.DepartmentRouter.Id)]
    [Authorize(Roles = Roles.HrAdmin)]
    [ProducesResponseType(typeof(ApiResponse<DepartmentResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status422UnprocessableEntity)]
    public async Task<ActionResult<ApiResponse<DepartmentResponse>>> Update(int id, [FromBody] UpdateDepartmentCommand command, CancellationToken cancellationToken)
    {
        command.Id = id;
        var department = await _sender.Send(command, cancellationToken);
        return Ok(new ApiResponse<DepartmentResponse> { Data = department, Success = true, Message = "Department saved." });
    }

    // There is no DELETE: old tickets and employees still point at the department.
    [HttpPost(BaseRouter.DepartmentRouter.Deactivate)]
    [Authorize(Roles = Roles.HrAdmin)]
    [ProducesResponseType(typeof(ApiResponse<DepartmentResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status422UnprocessableEntity)]
    public async Task<ActionResult<ApiResponse<DepartmentResponse>>> Deactivate(int id, CancellationToken cancellationToken)
    {
        var department = await _sender.Send(new SetDepartmentActiveCommand(id, IsActive: false), cancellationToken);
        return Ok(new ApiResponse<DepartmentResponse> { Data = department, Success = true, Message = "Department deactivated." });
    }

    [HttpPost(BaseRouter.DepartmentRouter.Activate)]
    [Authorize(Roles = Roles.HrAdmin)]
    [ProducesResponseType(typeof(ApiResponse<DepartmentResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status422UnprocessableEntity)]
    public async Task<ActionResult<ApiResponse<DepartmentResponse>>> Activate(int id, CancellationToken cancellationToken)
    {
        var department = await _sender.Send(new SetDepartmentActiveCommand(id, IsActive: true), cancellationToken);
        return Ok(new ApiResponse<DepartmentResponse> { Data = department, Success = true, Message = "Department activated." });
    }
    #endregion
}
