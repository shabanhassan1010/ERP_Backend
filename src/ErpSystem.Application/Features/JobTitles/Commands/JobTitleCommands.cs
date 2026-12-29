#region
using System.Text.Json.Serialization;
using ErpSystem.Application.Features.JobTitles.DTOs;
using ErpSystem.Domain.Enums;
using MediatR;
#endregion

namespace ErpSystem.Application.Features.JobTitles.Commands;

// No CompanyId: all companies share the job titles, so HR writes "Accountant" once.
public abstract class JobTitleFields
{
    public string NameEn { get; set; } = string.Empty;
    public string? NameAr { get; set; }
    public PositionLevel PositionLevel { get; set; }   // decides who a person with this title reports to
}

public class CreateJobTitleCommand : JobTitleFields, IRequest<JobTitleResponse>
{
}

public class UpdateJobTitleCommand : JobTitleFields, IRequest<JobTitleResponse>
{
    [JsonIgnore]   // comes from the address, not from the body
    public int Id { get; set; }
}

// One command for both buttons: deactivate (false) and activate (true).
public record SetJobTitleActiveCommand(int Id, bool IsActive) : IRequest<JobTitleResponse>;
