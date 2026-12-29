namespace ErpSystem.Application.Features.Departments.DTOs;

// What is still active inside a department. All must be 0 before it can be deactivated.
public record DepartmentUses(int Employees, int Teams, int WorkDomains);
