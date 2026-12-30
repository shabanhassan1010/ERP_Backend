#region
using System.Text.Json.Serialization;
using ErpSystem.Application.Features.Employees.DTOs;
using FluentValidation;
using MediatR;
#endregion

namespace ErpSystem.Application.Features.Employees.Leaving;

// The first step of the screen: who is under this person?
public record GetLeavingQuery(int EmployeeId) : IRequest<LeavingResponse>;

// The second step: the person left the company.
public class DeactivateEmployeeCommand : IRequest<EmployeeStatusResponse>
{
    [JsonIgnore]   // comes from the address, not from the body
    public int EmployeeId { get; set; }
    public DateOnly? LeftOn { get; set; }                   // the last working day: today or before
    public List<ReportChoice> Reports { get; set; } = [];   // only for those with more than one possible manager
}

public class DeactivateEmployeeCommandValidator : AbstractValidator<DeactivateEmployeeCommand>
{
    public DeactivateEmployeeCommandValidator(TimeProvider timeProvider)
    {
        RuleFor(x => x.LeftOn).MustBeTodayOrBefore(timeProvider, "Enter the last working day.");
        RuleFor(x => x.Reports).MustBeValidReports();
    }
}
