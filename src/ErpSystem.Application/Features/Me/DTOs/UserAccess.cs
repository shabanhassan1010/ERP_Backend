namespace ErpSystem.Application.Features.Me.DTOs;

// From the repository to the handler. EmployeeName is null for a login without an employee, such as the first admin.
public record UserAccess(string UserName, string? EmployeeName, List<string> Roles);
