#region
using ErpSystem.API.Helper;
using ErpSystem.Application.Common.Models;
using ErpSystem.Application.Features.Me.DTOs;
using ErpSystem.Application.Features.Me.Queries.GetMyAccess;
using ErpSystem.Application.Features.Me.Queries.GetMyProfile;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
#endregion

namespace ErpSystem.API.Controllers;

[ApiController]
[Authorize]   // any signed-in person
public class MeController : ControllerBase
{
    private readonly ISender _sender;

    public MeController(ISender sender)
    {
        _sender = sender;
    }

    [HttpGet(BaseRouter.MeRouter.Access)]
    [ResponseCache(NoStore = true)]   // the browser must not keep it: the next person on this PC has other pages
    [ProducesResponseType(typeof(ApiResponse<MyAccessResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<ApiResponse<MyAccessResponse>>> GetAccess(CancellationToken cancellationToken)
    {
        var access = await _sender.Send(new GetMyAccessQuery(), cancellationToken);
        return Ok(new ApiResponse<MyAccessResponse> { Data = access, Success = true });
    }

    [HttpGet(BaseRouter.MeRouter.Profile)]
    [ResponseCache(NoStore = true)]   // the same reason
    [ProducesResponseType(typeof(ApiResponse<MyProfileResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<ApiResponse<MyProfileResponse>>> GetProfile(CancellationToken cancellationToken)
    {
        var profile = await _sender.Send(new GetMyProfileQuery(), cancellationToken);
        return Ok(new ApiResponse<MyProfileResponse> { Data = profile, Success = true });
    }
}
