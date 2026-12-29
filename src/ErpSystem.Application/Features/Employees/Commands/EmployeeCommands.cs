#region
using System.Text.Json.Serialization;
using ErpSystem.Application.Features.Employees.DTOs;
using MediatR;
#endregion

namespace ErpSystem.Application.Features.Employees.Commands;

public abstract class EmployeeFields
{
    public string NameEn { get; set; } = string.Empty;
    public string? NameAr { get; set; }
    public string? Email { get; set; }
    public DateOnly? HireDate { get; set; }
    public int JobTitleId { get; set; }
    public int? ManagerEmployeeId { get; set; }   // may be empty when only one person fits
}

// No EmployeeCode: the system makes it. No CompanyId: the department already belongs to one company.
public class CreateEmployeeCommand : EmployeeFields, IRequest<CreateEmployeeResponse>
{
    public int DepartmentId { get; set; }
}

// No DepartmentId: moving to another department is its own story (HR-04), because tickets and teams are involved.
public class UpdateEmployeeCommand : EmployeeFields, IRequest<EmployeeResponse>
{
    [JsonIgnore]   // comes from the address, not from the body
    public int Id { get; set; }
}
