namespace ErpSystem.Application.Features.Branches.DTOs;

public class BranchResponse
{
    public int BranchId { get; set; }
    public int CompanyId { get; set; }
    public string CompanyName { get; set; } = string.Empty;
    public string NameEn { get; set; } = string.Empty;
    public string? NameAr { get; set; }
    public bool IsActive { get; set; }
}
