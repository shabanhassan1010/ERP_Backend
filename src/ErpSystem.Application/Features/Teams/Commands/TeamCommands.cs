#region
using System.Text.Json.Serialization;
using ErpSystem.Application.Features.Teams.DTOs;
using FluentValidation;
using MediatR;
#endregion

namespace ErpSystem.Application.Features.Teams.Commands;

public abstract class TeamFields
{
    public string NameEn { get; set; } = string.Empty;
    public string? NameAr { get; set; }
    public string? Description { get; set; }
}

// The department is not in the body: it is the department of the manager or the supervisor who asks.
public class CreateTeamCommand : TeamFields, IRequest<TeamDetailsResponse>;

public class UpdateTeamCommand : TeamFields, IRequest<TeamDetailsResponse>
{
    [JsonIgnore]   // comes from the address, not from the body
    public int TeamId { get; set; }
    public byte[] RowVersion { get; set; } = [];   // the one that came with the team. Text in JSON
}

public class AddTeamMembersCommand : IRequest<TeamDetailsResponse>
{
    [JsonIgnore]
    public int TeamId { get; set; }
    public List<int> EmployeeIds { get; set; } = [];
}

public record RemoveTeamMemberCommand(int TeamId, int EmployeeId) : IRequest<TeamDetailsResponse>;

public class SetKeyPersonCommand : IRequest<TeamDetailsResponse>
{
    [JsonIgnore]
    public int TeamId { get; set; }
    public int EmployeeId { get; set; }   // somebody who is in the team already
}

// For a new team, and for one that was deactivated before.
public record ActivateTeamCommand(int TeamId) : IRequest<TeamDetailsResponse>;

public class DeactivateTeamCommand : IRequest<TeamDetailsResponse>
{
    [JsonIgnore]
    public int TeamId { get; set; }
    public string Reason { get; set; } = string.Empty;
}

#region Validators
public class TeamFieldsValidator : AbstractValidator<TeamFields>
{
    public TeamFieldsValidator()
    {
        RuleFor(x => x.NameEn).NotEmpty().WithMessage("Enter the name.").MaximumLength(100);
        RuleFor(x => x.NameAr).MaximumLength(100);
        RuleFor(x => x.Description).MaximumLength(500);
    }
}

public class CreateTeamCommandValidator : AbstractValidator<CreateTeamCommand>
{
    public CreateTeamCommandValidator() => Include(new TeamFieldsValidator());
}

public class UpdateTeamCommandValidator : AbstractValidator<UpdateTeamCommand>
{
    public UpdateTeamCommandValidator()
    {
        Include(new TeamFieldsValidator());
        RuleFor(x => x.RowVersion).NotEmpty().WithMessage("The version of the team is missing. Open the team again.");
    }
}

public class AddTeamMembersCommandValidator : AbstractValidator<AddTeamMembersCommand>
{
    public AddTeamMembersCommandValidator()
    {
        RuleFor(x => x.EmployeeIds)
            .Cascade(CascadeMode.Stop)
            .NotEmpty().WithMessage("Choose at least one person.")
            .Must(ids => ids.Count <= 100).WithMessage("Add at most 100 people at a time.")
            .Must(ids => ids.Distinct().Count() == ids.Count).WithMessage("The same person is in the list twice.");
    }
}

public class SetKeyPersonCommandValidator : AbstractValidator<SetKeyPersonCommand>
{
    public SetKeyPersonCommandValidator()
    {
        RuleFor(x => x.EmployeeId).GreaterThan(0).WithMessage("Choose the Key Person.");
    }
}

public class DeactivateTeamCommandValidator : AbstractValidator<DeactivateTeamCommand>
{
    public DeactivateTeamCommandValidator()
    {
        RuleFor(x => x.Reason).NotEmpty().WithMessage("Enter the reason.").MaximumLength(500);
    }
}
#endregion
