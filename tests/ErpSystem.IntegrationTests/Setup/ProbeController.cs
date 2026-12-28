using ErpSystem.Domain.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ErpSystem.IntegrationTests.Setup;

// Exists in the tests only. It stands for "any other endpoint" of the system.
[ApiController]
public class ProbeController : ControllerBase
{
    public const string Any = "probe/any";
    public const string AdminOnly = "probe/admin";

    [HttpGet(Any)]   // no [Authorize] on purpose: it must be closed anyway
    public IActionResult GetAny() => Ok();

    [HttpGet(AdminOnly)]
    [Authorize(Roles = nameof(AppRole.SystemAdmin))]
    public IActionResult GetAdminOnly() => Ok();
}
