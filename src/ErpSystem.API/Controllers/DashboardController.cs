#region
using ErpSystem.API.Helper;
using ErpSystem.Application.Common.Models;
using ErpSystem.Application.Features.Dashboard;
using ErpSystem.Application.Features.Dashboard.DTOs;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
#endregion

namespace ErpSystem.API.Controllers;

[ApiController]
[Authorize]   // any signed-in person: the handler gives each one only their own parts
[ResponseCache(NoStore = true)]   // the browser must not keep it: the next person on this PC sees other numbers
public class DashboardController : ControllerBase
{
    private readonly ISender _sender;

    public DashboardController(ISender sender)
    {
        _sender = sender;
    }

    [HttpGet(BaseRouter.DashboardRouter.Base)]
    [ProducesResponseType(typeof(ApiResponse<DashboardResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<ApiResponse<DashboardResponse>>> Get(CancellationToken cancellationToken)
    {
        var dashboard = await _sender.Send(new GetDashboardQuery(), cancellationToken);
        return Ok(new ApiResponse<DashboardResponse> { Data = dashboard, Success = true });
    }

    // HR: any department. An owner: those of their company and of the companies under it. A manager: their own. Everybody else gets 404.
    [HttpGet(BaseRouter.DashboardRouter.Department)]
    [ProducesResponseType(typeof(ApiResponse<DepartmentDashboard>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ApiResponse<DepartmentDashboard>>> GetDepartment(int id, CancellationToken cancellationToken)
    {
        var department = await _sender.Send(new GetDepartmentDashboardQuery(id), cancellationToken);
        return Ok(new ApiResponse<DepartmentDashboard> { Data = department, Success = true });
    }
}
