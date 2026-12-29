#region
using ErpSystem.API.Helper;
using ErpSystem.Application.Common.Models;
using ErpSystem.Application.Features.JobTitles.Commands;
using ErpSystem.Application.Features.JobTitles.DTOs;
using ErpSystem.Application.Features.JobTitles.Queries;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
#endregion

namespace ErpSystem.API.Controllers;

// HR and the system admin read. Only HR writes: an endpoint with its own [Authorize] needs both.
[ApiController]
[Authorize(Roles = Roles.HrOrSystemAdmin)]
[ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status403Forbidden)]
public class JobTitlesController : ControllerBase
{
    private readonly ISender _sender;

    public JobTitlesController(ISender sender)
    {
        _sender = sender;
    }

    #region Read
    [HttpGet(BaseRouter.JobTitleRouter.Base)]
    public async Task<ActionResult<ApiResponse<PagedResult<JobTitleResponse>>>> GetPage([FromQuery] GetJobTitlesQuery query, CancellationToken cancellationToken)
    {
        var page = await _sender.Send(query, cancellationToken);
        return Ok(new ApiResponse<PagedResult<JobTitleResponse>> { Data = page, Success = true });
    }

    [HttpGet(BaseRouter.JobTitleRouter.Id)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ApiResponse<JobTitleResponse>>> Get(int id, CancellationToken cancellationToken)
    {
        var jobTitle = await _sender.Send(new GetJobTitleQuery(id), cancellationToken);
        return Ok(new ApiResponse<JobTitleResponse> { Data = jobTitle, Success = true });
    }
    #endregion

    #region Write
    [HttpPost(BaseRouter.JobTitleRouter.Base)]
    [Authorize(Roles = Roles.HrAdmin)]
    [ProducesResponseType(typeof(ApiResponse<JobTitleResponse>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status422UnprocessableEntity)]
    public async Task<ActionResult<ApiResponse<JobTitleResponse>>> Create([FromBody] CreateJobTitleCommand command, CancellationToken cancellationToken)
    {
        var jobTitle = await _sender.Send(command, cancellationToken);
        return CreatedAtAction(nameof(Get), new { id = jobTitle.JobTitleId }, new ApiResponse<JobTitleResponse> { Data = jobTitle, Success = true, Message = "Job title added." });
    }

    [HttpPut(BaseRouter.JobTitleRouter.Id)]
    [Authorize(Roles = Roles.HrAdmin)]
    [ProducesResponseType(typeof(ApiResponse<JobTitleResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status422UnprocessableEntity)]
    public async Task<ActionResult<ApiResponse<JobTitleResponse>>> Update(int id, [FromBody] UpdateJobTitleCommand command, CancellationToken cancellationToken)
    {
        command.Id = id;
        var jobTitle = await _sender.Send(command, cancellationToken);
        return Ok(new ApiResponse<JobTitleResponse> { Data = jobTitle, Success = true, Message = "Job title saved." });
    }

    // There is no DELETE: employees still point at the job title.
    [HttpPost(BaseRouter.JobTitleRouter.Deactivate)]
    [Authorize(Roles = Roles.HrAdmin)]
    [ProducesResponseType(typeof(ApiResponse<JobTitleResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status422UnprocessableEntity)]
    public async Task<ActionResult<ApiResponse<JobTitleResponse>>> Deactivate(int id, CancellationToken cancellationToken)
    {
        var jobTitle = await _sender.Send(new SetJobTitleActiveCommand(id, IsActive: false), cancellationToken);
        return Ok(new ApiResponse<JobTitleResponse> { Data = jobTitle, Success = true, Message = "Job title deactivated." });
    }

    [HttpPost(BaseRouter.JobTitleRouter.Activate)]
    [Authorize(Roles = Roles.HrAdmin)]
    [ProducesResponseType(typeof(ApiResponse<JobTitleResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status422UnprocessableEntity)]
    public async Task<ActionResult<ApiResponse<JobTitleResponse>>> Activate(int id, CancellationToken cancellationToken)
    {
        var jobTitle = await _sender.Send(new SetJobTitleActiveCommand(id, IsActive: true), cancellationToken);
        return Ok(new ApiResponse<JobTitleResponse> { Data = jobTitle, Success = true, Message = "Job title activated." });
    }
    #endregion
}
