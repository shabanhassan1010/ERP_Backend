namespace ErpSystem.Application.Features.Departments.DTOs;

public class DepartmentResponse
{
    public int DepartmentId { get; set; }
    public int CompanyId { get; set; }
    public string CompanyName { get; set; } = string.Empty;
    public int? BranchId { get; set; }          // null = not tied to a branch
    public string? BranchName { get; set; }
    public string Code { get; set; } = string.Empty;
    public string NameEn { get; set; } = string.Empty;
    public string? NameAr { get; set; }
    public bool IsActive { get; set; }
}
