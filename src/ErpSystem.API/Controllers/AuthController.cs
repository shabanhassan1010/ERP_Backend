#region
using ErpSystem.API.Helper;
using ErpSystem.Application.Common.Models;
using ErpSystem.Application.Features.Auth.Commands.ChangePassword;
using ErpSystem.Application.Features.Auth.Commands.Login;
using ErpSystem.Application.Features.Auth.DTOs;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
#endregion

namespace ErpSystem.API.Controllers;

[ApiController]
public class AuthController : ControllerBase
{
    private const string RefreshTokenCookie = "erp_refresh";  //  to store refresh token in it (erp_refresh) and not in local storage, because local storage is accessible by JavaScript, which is a security risk. The cookie is HttpOnly, so JavaScript can't read it.

    #region Fields
    private readonly ISender _sender;
    #endregion

    #region Constructor
    public AuthController(ISender sender)
    {
        _sender = sender;
    }
    #endregion

    #region Login
    [HttpPost(BaseRouter.AuthRouter.Login)]
    [AllowAnonymous]   // the only way in without a token
    [EnableRateLimiting(ModuleApiDependencies.LoginRateLimit)]   // 40 tries a minute from one address
    [ProducesResponseType(typeof(ApiResponse<LoginResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status429TooManyRequests)]
    public async Task<ActionResult<ApiResponse<LoginResponse>>> Login([FromBody] LoginCommand command, CancellationToken cancellationToken)
    {
        var result = await _sender.Send(command, cancellationToken);

        WriteRefreshTokenCookie(result.RefreshToken);
        return Ok(new ApiResponse<LoginResponse> { Data = result.Response, Success = true, Message = "Signed in." });
    }
    #endregion

    #region Change password
    [HttpPost(BaseRouter.AuthRouter.ChangePassword)]
    [AllowBeforePasswordChange]
    [ProducesResponseType(typeof(ApiResponse<LoginResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status422UnprocessableEntity)]
    public async Task<ActionResult<ApiResponse<LoginResponse>>> ChangePassword([FromBody] ChangePasswordCommand command, CancellationToken cancellationToken)
    {
        var result = await _sender.Send(command, cancellationToken);

        // The old tokens stopped with the old password. These new ones let this device continue without a new sign-in.
        WriteRefreshTokenCookie(result.RefreshToken);
        return Ok(new ApiResponse<LoginResponse> { Data = result.Response, Success = true, Message = "Password changed." });
    }
    #endregion

    #region Private Methods
    private void WriteRefreshTokenCookie(RefreshTokenResult refreshToken)
    {
        Response.Cookies.Append(RefreshTokenCookie, refreshToken.Token, new CookieOptions
        {
            HttpOnly = true,                              // JavaScript can't read it
            Secure = true,                                // sent over HTTPS only
            SameSite = SameSiteMode.Strict,               // not sent when another site calls our API
            Path = "/" + BaseRouter.AuthRouter.Base,      // sent to the sign-in endpoints only, not with every request
            Expires = refreshToken.ExpiresAt
        });
    }
    #endregion
}
