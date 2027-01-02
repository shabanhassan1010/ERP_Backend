#region
using System.Text.Json.Serialization;
using ErpSystem.Application.Features.WorkDomains.DTOs;
using ErpSystem.Domain.Enums;
using FluentValidation;
using MediatR;
#endregion

namespace ErpSystem.Application.Features.WorkDomains.Commands;

// SLA, serving other companies and automatic closing are not here. They need a calendar, and come with their own stories.
public abstract class WorkDomainFields
{
    public string NameEn { get; set; } = string.Empty;
    public string? NameAr { get; set; }
    public bool TicketsEnabled { get; set; }
    public bool TasksEnabled { get; set; }
    public bool ProjectsEnabled { get; set; }
    public bool EvaluationEnabled { get; set; }       // the rating of the requester closes the ticket
    public bool AllowSelfClaim { get; set; }          // a member may take a ticket from the queue of the team
    public bool RequireReassignReason { get; set; }   // a reason is needed to give a ticket to somebody else
}

public class CreateWorkDomainCommand : WorkDomainFields, IRequest<WorkDomainDetailsResponse>
{
    public int DepartmentId { get; set; }
    public string? Code { get; set; }   // null = the code of the department. Type another one when that is taken
}

// No Code and no DepartmentId: they never change, because the ticket numbers and the tickets belong to them.
public class UpdateWorkDomainCommand : WorkDomainFields, IRequest<WorkDomainDetailsResponse>
{
    [JsonIgnore]   // comes from the address, not from the body
    public int WorkDomainId { get; set; }
}

public class AddWorkDomainStaffCommand : IRequest<WorkDomainDetailsResponse>
{
    [JsonIgnore]
    public int WorkDomainId { get; set; }
    public int EmployeeId { get; set; }
    public WorkDomainRole Role { get; set; }
}

public record EndWorkDomainStaffCommand(int WorkDomainId, int StaffId) : IRequest<WorkDomainDetailsResponse>;

#region Validators
public class WorkDomainFieldsValidator : AbstractValidator<WorkDomainFields>
{
    public WorkDomainFieldsValidator()
    {
        RuleFor(x => x.NameEn).NotEmpty().WithMessage("Enter the English name.").MaximumLength(150);
        RuleFor(x => x.NameAr).MaximumLength(150);
        RuleFor(x => x.TicketsEnabled)
            .Must((fields, _) => fields.TicketsEnabled || fields.TasksEnabled || fields.ProjectsEnabled)
            .WithMessage("Turn on at least one of tickets, tasks and projects.");
    }
}

public class CreateWorkDomainCommandValidator : AbstractValidator<CreateWorkDomainCommand>
{
    // Short, because people read it in every ticket number: IT-T-2027-000001. The column of the number has 30 places.
    public const string CodeRule = "^[A-Za-z0-9]{2,10}$";

    public CreateWorkDomainCommandValidator()
    {
        Include(new WorkDomainFieldsValidator());
        RuleFor(x => x.DepartmentId).GreaterThan(0).WithMessage("Choose the department.");
        RuleFor(x => x.Code).Matches(CodeRule).WithMessage("The code must be 2 to 10 English letters or digits.").When(x => !string.IsNullOrWhiteSpace(x.Code));
    }
}

public class UpdateWorkDomainCommandValidator : AbstractValidator<UpdateWorkDomainCommand>
{
    public UpdateWorkDomainCommandValidator() => Include(new WorkDomainFieldsValidator());
}

public class AddWorkDomainStaffCommandValidator : AbstractValidator<AddWorkDomainStaffCommand>
{
    public AddWorkDomainStaffCommandValidator()
    {
        RuleFor(x => x.EmployeeId).GreaterThan(0).WithMessage("Choose the person.");
        RuleFor(x => x.Role).IsInEnum().WithMessage("Choose the role.");
    }
}
#endregion
