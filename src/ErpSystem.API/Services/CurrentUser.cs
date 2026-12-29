using ErpSystem.Application.Interfaces;

namespace ErpSystem.API.Services;

public class CurrentUser : ICurrentUser
{
    private readonly IHttpContextAccessor _httpContextAccessor;

    public CurrentUser(IHttpContextAccessor httpContextAccessor)
    {
        _httpContextAccessor = httpContextAccessor;
    }

    // "sub" = the user id inside the access token. See TokenService.
    public Guid UserId => Guid.TryParse(_httpContextAccessor.HttpContext?.User.FindFirst("sub")?.Value, out var userId)
        ? userId
        : throw new InvalidOperationException("Nobody is signed in. This code must run only behind an endpoint that needs a token.");

    public int? EmployeeId => int.TryParse(_httpContextAccessor.HttpContext?.User.FindFirst("employeeId")?.Value, out var employeeId)
        ? employeeId
        : null;
}
