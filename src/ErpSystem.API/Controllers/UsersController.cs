#region
using ErpSystem.API.Helper;
using ErpSystem.Application.Common.Models;
using ErpSystem.Application.Features.Users.ChangeRoles;
using ErpSystem.Application.Features.Users.CreateHrAdmin;
using ErpSystem.Application.Features.Users.CreateUser;
using ErpSystem.Application.Features.Users.DisableUser;
using ErpSystem.Application.Features.Users.DTOs;
using ErpSystem.Application.Features.Users.LinkEmployee;
using ErpSystem.Application.Features.Users.Queries;
using ErpSystem.Application.Features.Users.ResetPassword;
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

    #region Read
    [HttpGet(BaseRouter.UserRouter.Base)]
    public async Task<ActionResult<ApiResponse<PagedResult<UserResponse>>>> GetPage([FromQuery] GetUsersQuery query, CancellationToken cancellationToken)
    {
        var page = await _sender.Send(query, cancellationToken);
        return Ok(new ApiResponse<PagedResult<UserResponse>> { Data = page, Success = true });
    }

    [HttpGet(BaseRouter.UserRouter.Id)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ApiResponse<UserResponse>>> Get(Guid id, CancellationToken cancellationToken)
    {
        var user = await _sender.Send(new GetUserQuery(id), cancellationToken);
        return Ok(new ApiResponse<UserResponse> { Data = user, Success = true });
    }
    #endregion

    #region Write
    // A login for an employee that HR has recorded.
    [HttpPost(BaseRouter.UserRouter.Base)]
    [ProducesResponseType(typeof(ApiResponse<UserResponse>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status422UnprocessableEntity)]
    public async Task<ActionResult<ApiResponse<UserResponse>>> Create([FromBody] CreateUserCommand command, CancellationToken cancellationToken)
    {
        var user = await _sender.Send(command, cancellationToken);
        return CreatedAtAction(nameof(Get), new { id = user.Id }, new ApiResponse<UserResponse> { Data = user, Success = true, Message = "Login created." });
    }

    // For a login that was made before its employee record, such as the first HR person.
    [HttpPut(BaseRouter.UserRouter.Employee)]
    [ProducesResponseType(typeof(ApiResponse<UserResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status422UnprocessableEntity)]
    public async Task<ActionResult<ApiResponse<UserResponse>>> LinkEmployee(Guid id, [FromBody] LinkEmployeeCommand command, CancellationToken cancellationToken)
    {
        command.UserId = id;
        var user = await _sender.Send(command, cancellationToken);
        return Ok(new ApiResponse<UserResponse> { Data = user, Success = true, Message = "Login linked to the employee." });
    }

    // Give or take SystemAdmin and HrAdmin. The body has all the roles that the person must have after it.
    [HttpPut(BaseRouter.UserRouter.Roles)]
    [ProducesResponseType(typeof(ApiResponse<UserResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status422UnprocessableEntity)]
    public async Task<ActionResult<ApiResponse<UserResponse>>> ChangeRoles(Guid id, [FromBody] ChangeRolesCommand command, CancellationToken cancellationToken)
    {
        command.UserId = id;
        var user = await _sender.Send(command, cancellationToken);
        return Ok(new ApiResponse<UserResponse> { Data = user, Success = true, Message = "Roles saved." });
    }

    // For a person who forgot the password. All their open sessions end.
    [HttpPost(BaseRouter.UserRouter.ResetPassword)]
    [ProducesResponseType(typeof(ApiResponse<UserResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status422UnprocessableEntity)]
    public async Task<ActionResult<ApiResponse<UserResponse>>> ResetPassword(Guid id, [FromBody] ResetPasswordCommand command, CancellationToken cancellationToken)
    {
        command.UserId = id;
        var user = await _sender.Send(command, cancellationToken);
        return Ok(new ApiResponse<UserResponse> { Data = user, Success = true, Message = "Password reset. The person must change it at the next sign-in." });
    }

    // The person is signed out at once and can't sign in, until an admin enables the login.
    [HttpPost(BaseRouter.UserRouter.Disable)]
    [ProducesResponseType(typeof(ApiResponse<UserResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status422UnprocessableEntity)]
    public async Task<ActionResult<ApiResponse<UserResponse>>> Disable(Guid id, CancellationToken cancellationToken)
    {
        var user = await _sender.Send(new DisableUserCommand(id), cancellationToken);
        return Ok(new ApiResponse<UserResponse> { Data = user, Success = true, Message = "Login disabled." });
    }

    [HttpPost(BaseRouter.UserRouter.Enable)]
    [ProducesResponseType(typeof(ApiResponse<UserResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status422UnprocessableEntity)]
    public async Task<ActionResult<ApiResponse<UserResponse>>> Enable(Guid id, CancellationToken cancellationToken)
    {
        var user = await _sender.Send(new EnableUserCommand(id), cancellationToken);
        return Ok(new ApiResponse<UserResponse> { Data = user, Success = true, Message = "Login enabled." });
    }

    // A login for HR without an employee record.
    [HttpPost(BaseRouter.UserRouter.HrAdmin)]
    [ProducesResponseType(typeof(ApiResponse<UserResponse>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ApiResponse<UserResponse>>> CreateHrAdmin([FromBody] CreateHrAdminCommand command, CancellationToken cancellationToken)
    {
        var user = await _sender.Send(command, cancellationToken);
        return CreatedAtAction(nameof(Get), new { id = user.Id }, new ApiResponse<UserResponse> { Data = user, Success = true, Message = "Login created." });
    }
    #endregion
}
