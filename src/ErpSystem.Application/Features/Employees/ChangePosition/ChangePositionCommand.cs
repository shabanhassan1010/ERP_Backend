#region
using System.Text.Json.Serialization;
using ErpSystem.Application.Features.Employees.DTOs;
using FluentValidation;
using MediatR;
#endregion

namespace ErpSystem.Application.Features.Employees.ChangePosition;

// The first step of the screen: what would happen?
public record GetPositionChangeQuery(int EmployeeId, int JobTitleId) : IRequest<PositionChangeResponse>;

// The second step: do it. A job title in another position, up or down.
public class ChangePositionCommand : IRequest<ChangePositionResponse>
{
    [JsonIgnore]   // comes from the address, not from the body
    public int EmployeeId { get; set; }
    public int JobTitleId { get; set; }
    public int? ManagerEmployeeId { get; set; }        // may be empty when only one person fits
    public List<ReportChoice> Reports { get; set; } = [];   // only for those with more than one possible manager
}

// "Ali reports to Omar from now on"
public class ReportChoice
{
    public int EmployeeId { get; set; }
    public int ManagerEmployeeId { get; set; }
}

public class ChangePositionCommandValidator : AbstractValidator<ChangePositionCommand>
{
    public ChangePositionCommandValidator()
    {
        RuleFor(x => x.JobTitleId).GreaterThan(0).WithMessage("Choose the job title.");
        RuleFor(x => x.Reports)
            .Cascade(CascadeMode.Stop)
            .NotNull().WithMessage("Send an empty list when nobody has to be chosen.")
            .Must(reports => reports.All(r => r is not null)).WithMessage("One of the choices is empty.")
            .Must(reports => reports.Select(r => r.EmployeeId).Distinct().Count() == reports.Count).WithMessage("The same person is in the list twice.");
    }
}
