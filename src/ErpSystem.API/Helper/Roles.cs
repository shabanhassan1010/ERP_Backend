using ErpSystem.Domain.Enums;

namespace ErpSystem.API.Helper;

// For [Authorize(Roles = ...)]. A comma means "or".
public static class Roles
{
    public const string SystemAdmin = nameof(AppRole.SystemAdmin);
    public const string HrAdmin = nameof(AppRole.HrAdmin);
    public const string HrOrSystemAdmin = HrAdmin + "," + SystemAdmin;
}
