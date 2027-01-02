using ErpSystem.Domain.Enums;

namespace ErpSystem.Application.Features.Me.DTOs;

// From the repository to the handler. EmployeeName is null for a login without an employee, such as the first admin.
public record UserAccess(string UserName, string? EmployeeName, List<string> Roles, UserPlace? Place);

// Where an active employee stands in the company. Null for a login without an employee.
// HasWorkDomain = the manager or the setup admin of a department that offers a service.
public record UserPlace(int EmployeeId, PositionLevel PositionLevel, int CompanyId, int DepartmentId, bool IsInATeam, bool HasWorkDomain);
