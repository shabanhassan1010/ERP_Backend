#region
using System.Text.Json.Serialization;
using ErpSystem.Application.Features.Employees;
using FluentValidation;
using MediatR;
#endregion

namespace ErpSystem.Application.Features.Companies.ChangeOwner;

// The first step of the screen: what would happen?
public class GetOwnerChangeQuery : IRequest<OwnerChangeResponse>
{
    public int CompanyId { get; set; }
    public int EmployeeId { get; set; }   // the new owner: an active employee of the same company
}

// The second step: do it. The old owner leaves the company.
public class ChangeOwnerCommand : IRequest<ChangeOwnerResponse>
{
    [JsonIgnore]   // comes from the address, not from the body
    public int CompanyId { get; set; }
    public int EmployeeId { get; set; }
    public DateOnly? ChangedOn { get; set; }                // the last working day of the old owner, and the first day of the new one
    public List<ReportChoice> Reports { get; set; } = [];   // the people under the new owner until now: only those with more than one possible manager
}

public class ChangeOwnerCommandValidator : AbstractValidator<ChangeOwnerCommand>
{
    public ChangeOwnerCommandValidator(TimeProvider timeProvider)
    {
        RuleFor(x => x.EmployeeId).GreaterThan(0).WithMessage("Choose the new owner.");
        RuleFor(x => x.ChangedOn).MustBeTodayOrBefore(timeProvider, "Enter the day of the change.");
        RuleFor(x => x.Reports).MustBeValidReports();
    }
}
