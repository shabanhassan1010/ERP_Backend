#region
using System.Text.Json.Serialization;
using ErpSystem.Application.Features.Branches.DTOs;
using MediatR;
#endregion

namespace ErpSystem.Application.Features.Branches.Commands;

public abstract class BranchFields
{
    public string NameEn { get; set; } = string.Empty;
    public string? NameAr { get; set; }
}

public class CreateBranchCommand : BranchFields, IRequest<BranchResponse>
{
    public int CompanyId { get; set; }
}

// No CompanyId: a branch never moves to another company, because its departments belong to this one.
public class UpdateBranchCommand : BranchFields, IRequest<BranchResponse>
{
    [JsonIgnore]   // comes from the address, not from the body
    public int Id { get; set; }
}

// One command for both buttons: deactivate (false) and activate (true).
public record SetBranchActiveCommand(int Id, bool IsActive) : IRequest<BranchResponse>;
