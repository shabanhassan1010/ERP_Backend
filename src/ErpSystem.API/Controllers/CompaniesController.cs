#region
using ErpSystem.API.Helper;
using ErpSystem.Application.Common.Models;
using ErpSystem.Application.Features.Companies.Commands;
using ErpSystem.Application.Features.Companies.DTOs;
using ErpSystem.Application.Features.Companies.Queries;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
#endregion

namespace ErpSystem.API.Controllers;

// HR and the system admin read. Only HR writes: an endpoint with its own [Authorize] needs both.
[ApiController]
[Authorize(Roles = Roles.HrOrSystemAdmin)]
[ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status403Forbidden)]
public class CompaniesController : ControllerBase
{
    private readonly ISender _sender;

    public CompaniesController(ISender sender)
    {
        _sender = sender;
    }

    #region Read
    [HttpGet(BaseRouter.CompanyRouter.Base)]
    public async Task<ActionResult<ApiResponse<PagedResult<CompanyResponse>>>> GetPage([FromQuery] GetCompaniesQuery query, CancellationToken cancellationToken)
    {
        var page = await _sender.Send(query, cancellationToken);
        return Ok(new ApiResponse<PagedResult<CompanyResponse>> { Data = page, Success = true });
    }

    [HttpGet(BaseRouter.CompanyRouter.Id)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ApiResponse<CompanyResponse>>> Get(int id, CancellationToken cancellationToken)
    {
        var company = await _sender.Send(new GetCompanyQuery(id), cancellationToken);
        return Ok(new ApiResponse<CompanyResponse> { Data = company, Success = true });
    }
    #endregion

    #region Write
    [HttpPost(BaseRouter.CompanyRouter.Base)]
    [Authorize(Roles = Roles.HrAdmin)]
    [ProducesResponseType(typeof(ApiResponse<CompanyResponse>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status422UnprocessableEntity)]
    public async Task<ActionResult<ApiResponse<CompanyResponse>>> Create([FromBody] CreateCompanyCommand command, CancellationToken cancellationToken)
    {
        var company = await _sender.Send(command, cancellationToken);
        return CreatedAtAction(nameof(Get), new { id = company.CompanyId }, new ApiResponse<CompanyResponse> { Data = company, Success = true, Message = "Company added." });
    }

    [HttpPut(BaseRouter.CompanyRouter.Id)]
    [Authorize(Roles = Roles.HrAdmin)]
    [ProducesResponseType(typeof(ApiResponse<CompanyResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status422UnprocessableEntity)]
    public async Task<ActionResult<ApiResponse<CompanyResponse>>> Update(int id, [FromBody] UpdateCompanyCommand command, CancellationToken cancellationToken)
    {
        command.Id = id;
        var company = await _sender.Send(command, cancellationToken);
        return Ok(new ApiResponse<CompanyResponse> { Data = company, Success = true, Message = "Company saved." });
    }

    // There is no DELETE: old tickets and employees still point at the company.
    [HttpPost(BaseRouter.CompanyRouter.Deactivate)]
    [Authorize(Roles = Roles.HrAdmin)]
    [ProducesResponseType(typeof(ApiResponse<CompanyResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status422UnprocessableEntity)]
    public async Task<ActionResult<ApiResponse<CompanyResponse>>> Deactivate(int id, CancellationToken cancellationToken)
    {
        var company = await _sender.Send(new SetCompanyActiveCommand(id, IsActive: false), cancellationToken);
        return Ok(new ApiResponse<CompanyResponse> { Data = company, Success = true, Message = "Company deactivated." });
    }

    [HttpPost(BaseRouter.CompanyRouter.Activate)]
    [Authorize(Roles = Roles.HrAdmin)]
    [ProducesResponseType(typeof(ApiResponse<CompanyResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status422UnprocessableEntity)]
    public async Task<ActionResult<ApiResponse<CompanyResponse>>> Activate(int id, CancellationToken cancellationToken)
    {
        var company = await _sender.Send(new SetCompanyActiveCommand(id, IsActive: true), cancellationToken);
        return Ok(new ApiResponse<CompanyResponse> { Data = company, Success = true, Message = "Company activated." });
    }
    #endregion
}
