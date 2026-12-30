using ErpSystem.Domain.Enums;

namespace ErpSystem.Application.Features.Employees.DTOs;

public class EmployeeResponse
{
    public int EmployeeId { get; set; }
    public string EmployeeCode { get; set; } = string.Empty;
    public string NameEn { get; set; } = string.Empty;
    public string? NameAr { get; set; }
    public string? Email { get; set; }
    public DateOnly? HireDate { get; set; }

    // The codes from before each transfer, newest first. The search finds them too.
    public List<string> OldCodes { get; set; } = [];

    public int CompanyId { get; set; }
    public string CompanyName { get; set; } = string.Empty;
    public int DepartmentId { get; set; }
    public string DepartmentName { get; set; } = string.Empty;
    public int JobTitleId { get; set; }
    public string JobTitleName { get; set; } = string.Empty;
    public PositionLevel PositionLevel { get; set; }

    public int? ManagerEmployeeId { get; set; }   // null only for the owner
    public string? ManagerName { get; set; }

    public bool HasLogin { get; set; }
    public bool IsActive { get; set; }
    public DateOnly? LeftOn { get; set; }   // the last working day. Null for everybody who works here now
}
