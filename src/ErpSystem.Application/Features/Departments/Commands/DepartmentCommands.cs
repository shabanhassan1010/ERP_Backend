#region
using System.Text.Json.Serialization;
using ErpSystem.Application.Features.Departments.DTOs;
using MediatR;
#endregion

namespace ErpSystem.Application.Features.Departments.Commands;

public abstract class DepartmentFields
{
    public string Code { get; set; } = string.Empty;   // short, such as IT or HR
    public string NameEn { get; set; } = string.Empty;
    public string? NameAr { get; set; }
    public int? BranchId { get; set; }                 // null = not tied to a branch
}

public class CreateDepartmentCommand : DepartmentFields, IRequest<DepartmentResponse>
{
    public int CompanyId { get; set; }
}

// No CompanyId: a department never moves to another company, because its employees and tickets belong to this one.
public class UpdateDepartmentCommand : DepartmentFields, IRequest<DepartmentResponse>
{
    [JsonIgnore]   // comes from the address, not from the body
    public int Id { get; set; }
}

// One command for both buttons: deactivate (false) and activate (true).
public record SetDepartmentActiveCommand(int Id, bool IsActive) : IRequest<DepartmentResponse>;
