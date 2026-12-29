#region
using ErpSystem.API.Helper;
using ErpSystem.Application.Common.Models;
using ErpSystem.Application.Features.Branches.Commands;
using ErpSystem.Application.Features.Branches.DTOs;
using ErpSystem.Application.Features.Branches.Queries;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
#endregion

namespace ErpSystem.API.Controllers;

// HR and the system admin read. Only HR writes: an endpoint with its own [Authorize] needs both.
[ApiController]
[Authorize(Roles = Roles.HrOrSystemAdmin)]
[ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status403Forbidden)]
public class BranchesController : ControllerBase
{
    private readonly ISender _sender;

    public BranchesController(ISender sender)
    {
        _sender = sender;
    }

    #region Read
    [HttpGet(BaseRouter.BranchRouter.Base)]
    public async Task<ActionResult<ApiResponse<PagedResult<BranchResponse>>>> GetPage([FromQuery] GetBranchesQuery query, CancellationToken cancellationToken)
    {
        var page = await _sender.Send(query, cancellationToken);
        return Ok(new ApiResponse<PagedResult<BranchResponse>> { Data = page, Success = true });
    }

    [HttpGet(BaseRouter.BranchRouter.Id)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ApiResponse<BranchResponse>>> Get(int id, CancellationToken cancellationToken)
    {
        var branch = await _sender.Send(new GetBranchQuery(id), cancellationToken);
        return Ok(new ApiResponse<BranchResponse> { Data = branch, Success = true });
    }
    #endregion

    #region Write
    [HttpPost(BaseRouter.BranchRouter.Base)]
    [Authorize(Roles = Roles.HrAdmin)]
    [ProducesResponseType(typeof(ApiResponse<BranchResponse>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status422UnprocessableEntity)]
    public async Task<ActionResult<ApiResponse<BranchResponse>>> Create([FromBody] CreateBranchCommand command, CancellationToken cancellationToken)
    {
        var branch = await _sender.Send(command, cancellationToken);
        return CreatedAtAction(nameof(Get), new { id = branch.BranchId }, new ApiResponse<BranchResponse> { Data = branch, Success = true, Message = "Branch added." });
    }

    [HttpPut(BaseRouter.BranchRouter.Id)]
    [Authorize(Roles = Roles.HrAdmin)]
    [ProducesResponseType(typeof(ApiResponse<BranchResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status422UnprocessableEntity)]
    public async Task<ActionResult<ApiResponse<BranchResponse>>> Update(int id, [FromBody] UpdateBranchCommand command, CancellationToken cancellationToken)
    {
        command.Id = id;
        var branch = await _sender.Send(command, cancellationToken);
        return Ok(new ApiResponse<BranchResponse> { Data = branch, Success = true, Message = "Branch saved." });
    }

    // There is no DELETE: old tickets and employees still point at the branch.
    [HttpPost(BaseRouter.BranchRouter.Deactivate)]
    [Authorize(Roles = Roles.HrAdmin)]
    [ProducesResponseType(typeof(ApiResponse<BranchResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status422UnprocessableEntity)]
    public async Task<ActionResult<ApiResponse<BranchResponse>>> Deactivate(int id, CancellationToken cancellationToken)
    {
        var branch = await _sender.Send(new SetBranchActiveCommand(id, IsActive: false), cancellationToken);
        return Ok(new ApiResponse<BranchResponse> { Data = branch, Success = true, Message = "Branch deactivated." });
    }

    [HttpPost(BaseRouter.BranchRouter.Activate)]
    [Authorize(Roles = Roles.HrAdmin)]
    [ProducesResponseType(typeof(ApiResponse<BranchResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status422UnprocessableEntity)]
    public async Task<ActionResult<ApiResponse<BranchResponse>>> Activate(int id, CancellationToken cancellationToken)
    {
        var branch = await _sender.Send(new SetBranchActiveCommand(id, IsActive: true), cancellationToken);
        return Ok(new ApiResponse<BranchResponse> { Data = branch, Success = true, Message = "Branch activated." });
    }
    #endregion
}
