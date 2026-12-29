#region
using ErpSystem.API.Helper;
using ErpSystem.Application.Common.Models;
using ErpSystem.Application.Features.Users.CreateHrAdmin;
using ErpSystem.Application.Features.Users.DTOs;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
#endregion

namespace ErpSystem.API.Controllers;

[ApiController]
[Authorize(Roles = Roles.SystemAdmin)]
public class UsersController : ControllerBase
{
    private readonly ISender _sender;

    public UsersController(ISender sender)
    {
        _sender = sender;
    }

    // A login for HR without an employee record. The logins of employees come with LG-07.
    [HttpPost(BaseRouter.UserRouter.HrAdmin)]
    [ProducesResponseType(typeof(ApiResponse<UserResponse>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ApiResponse<UserResponse>>> CreateHrAdmin([FromBody] CreateHrAdminCommand command, CancellationToken cancellationToken)
    {
        var user = await _sender.Send(command, cancellationToken);
        return StatusCode(StatusCodes.Status201Created, new ApiResponse<UserResponse> { Data = user, Success = true, Message = "Login created." });
    }
}
