#region
using System.Text.Json.Serialization;
using ErpSystem.Application.Features.Employees.DTOs;
using FluentValidation;
using MediatR;
#endregion

namespace ErpSystem.Application.Features.Employees.Transfer;

// The first step of the screen: what would happen?
public class GetTransferQuery : IRequest<PositionChangeResponse>
{
    public int EmployeeId { get; set; }
    public int DepartmentId { get; set; }   // where the person goes
    public int JobTitleId { get; set; }     // there. It can stay the same
}

// The second step: do it. Another department, of the same company or of another one.
public class TransferEmployeeCommand : IRequest<EmployeeStatusResponse>
{
    [JsonIgnore]   // comes from the address, not from the body
    public int EmployeeId { get; set; }
    public int DepartmentId { get; set; }
    public int JobTitleId { get; set; }
    public DateOnly? TransferredOn { get; set; }            // the first day in the new department: today or before
    public int? ManagerEmployeeId { get; set; }             // in the new department. May be empty when only one person fits
    public List<ReportChoice> Reports { get; set; } = [];   // the people who stay behind: only those with more than one possible manager
}

public class TransferEmployeeCommandValidator : AbstractValidator<TransferEmployeeCommand>
{
    public TransferEmployeeCommandValidator(TimeProvider timeProvider)
    {
        RuleFor(x => x.DepartmentId).GreaterThan(0).WithMessage("Choose the department.");
        RuleFor(x => x.JobTitleId).GreaterThan(0).WithMessage("Choose the job title.");
        RuleFor(x => x.TransferredOn).MustBeTodayOrBefore(timeProvider, "Enter the day of the transfer.");
        RuleFor(x => x.Reports).MustBeValidReports();
    }
}
