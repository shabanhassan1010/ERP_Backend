namespace ErpSystem.Application.Features.Companies.DTOs;

public class CompanyResponse
{
    public int CompanyId { get; set; }
    public string Code { get; set; } = string.Empty;
    public string NameEn { get; set; } = string.Empty;
    public string? NameAr { get; set; }
    public int? ParentCompanyId { get; set; }          // null = the top company of the group
    public string? ParentCompanyName { get; set; }
    public bool IsActive { get; set; }
}
