#region
using System.Text.Json.Serialization;
using ErpSystem.Application.Features.Companies.DTOs;
using MediatR;
#endregion

namespace ErpSystem.Application.Features.Companies.Commands;

// The fields of the form. They are the same for a new company and for an edit.
public abstract class CompanyFields
{
    public string Code { get; set; } = string.Empty;   // short, such as HO or ALX
    public string NameEn { get; set; } = string.Empty;
    public string? NameAr { get; set; }
    public int? ParentCompanyId { get; set; }
}

public class CreateCompanyCommand : CompanyFields, IRequest<CompanyResponse>
{
}

public class UpdateCompanyCommand : CompanyFields, IRequest<CompanyResponse>
{
    [JsonIgnore]   // comes from the address, not from the body
    public int Id { get; set; }
}

// One command for both buttons: deactivate (false) and activate (true).
public record SetCompanyActiveCommand(int Id, bool IsActive) : IRequest<CompanyResponse>;
