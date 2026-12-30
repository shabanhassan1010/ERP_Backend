#region
using System.Text.Json.Serialization;
using ErpSystem.Application.Features.Employees.DTOs;
using FluentValidation;
using MediatR;
#endregion

namespace ErpSystem.Application.Features.Employees.Returning;

// The first step of the screen: who can this person report to?
public record GetReturningQuery(int EmployeeId) : IRequest<ReturningResponse>;

// The second step: the person is back, with the same record, code, department and job title.
public class ActivateEmployeeCommand : IRequest<EmployeeStatusResponse>
{
    [JsonIgnore]   // comes from the address, not from the body
    public int EmployeeId { get; set; }
    public DateOnly? ReturnedOn { get; set; }      // the first working day: today or before
    public int? ManagerEmployeeId { get; set; }    // may be empty when only one person fits
}

public class ActivateEmployeeCommandValidator : AbstractValidator<ActivateEmployeeCommand>
{
    public ActivateEmployeeCommandValidator(TimeProvider timeProvider)
    {
        RuleFor(x => x.ReturnedOn).MustBeTodayOrBefore(timeProvider, "Enter the day of coming back.");
    }
}
