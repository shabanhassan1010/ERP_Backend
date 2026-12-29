using System.Text.Json.Serialization;

namespace ErpSystem.Domain.Enums;

// The three login roles. The names must be the same as the rows in AspNetRoles (RoleConfiguration).
// Owner, Manager and Supervisor are not here: they come from HR, not from the login.
[JsonConverter(typeof(JsonStringEnumConverter<AppRole>))]   // JSON says "HrAdmin", not 2
public enum AppRole
{
    SystemAdmin = 1,
    HrAdmin = 2,
    Employee = 3
}
