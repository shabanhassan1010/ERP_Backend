using ErpSystem.Domain.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace ErpSystem.IntegrationTests.Setup;

// Exists in the tests only. It stands for "any other endpoint" of the system.
[ApiController]
public class ProbeController : ControllerBase
{
    public const string Any = "probe/any";
    public const string AdminOnly = "probe/admin";
    public const string Broken = "probe/broken";
    public const string TooLarge = "probe/too-large";

    [HttpGet(Any)]   // no [Authorize] on purpose: it must be closed anyway
    public IActionResult GetAny() => Ok();

    [HttpGet(AdminOnly)]
    [Authorize(Roles = nameof(AppRole.SystemAdmin))]
    public IActionResult GetAdminOnly() => Ok();

    [HttpGet(Broken)]
    public IActionResult GetBroken() => throw new InvalidOperationException("secret detail");

    [HttpGet(TooLarge)]
    public IActionResult GetTooLarge() => throw new BadHttpRequestException("Request body too large.", StatusCodes.Status413PayloadTooLarge);
}
