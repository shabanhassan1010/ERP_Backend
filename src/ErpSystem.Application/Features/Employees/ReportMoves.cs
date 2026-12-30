#region
using ErpSystem.Application.Features.Employees.DTOs;
using ErpSystem.Domain.Exceptions;
using ErpSystem.Domain.Models.Organisation;
using FluentValidation;
using FluentValidation.Results;
#endregion

namespace ErpSystem.Application.Features.Employees;

// "Ali reports to Omar from now on"
public class ReportChoice
{
    public int EmployeeId { get; set; }
    public int ManagerEmployeeId { get; set; }
}

// One person who needs a new manager, and who fits.
public record ReportToMove(Employee Employee, List<PossibleManagerResponse> PossibleManagers);

// The people under somebody who gets another position, or who leaves. Both ask HR the same question, so both use this.
public static class ReportMoves
{
    // The new manager of each person who was under the employee. One possible name is taken by itself; more names need the choice of HR.
    public static Dictionary<int, PossibleManagerResponse> Choose(List<ReportToMove> reports, List<ReportChoice> choices)
    {
        if (choices.Any(c => reports.All(r => r.Employee.EmployeeId != c.EmployeeId)))
            throw new ConflictException("The people under this employee have changed. Open the form again.");

        var result = new Dictionary<int, PossibleManagerResponse>();
        List<ValidationFailure> missing = [];
        foreach (var (report, possible) in reports)
        {
            var chosenId = choices.Find(c => c.EmployeeId == report.EmployeeId)?.ManagerEmployeeId;
            if (chosenId is null && possible.Count > 1)
                missing.Add(new ValidationFailure("Reports", $"Choose who {report.NameEn} reports to."));
            else
                result[report.EmployeeId] = ReportingLine.Choose(possible, chosenId)!;
        }

        return missing.Count == 0 ? result : throw new ValidationException(missing);
    }

    public static void SetManager(Employee employee, PossibleManagerResponse manager)
    {
        employee.ManagerEmployeeId = manager.EmployeeId;
        employee.ManagerLevel = manager.PositionLevel;
    }

    public static MovedEmployeeResponse ToMoved(Employee employee)
    {
        return new MovedEmployeeResponse { EmployeeId = employee.EmployeeId, EmployeeCode = employee.EmployeeCode, NameEn = employee.NameEn };
    }

    // For the first step of the screen.
    public static List<ReportToMoveResponse> ToResponse(List<ReportToMove> reports)
    {
        return reports.Select(r => new ReportToMoveResponse
        {
            EmployeeId = r.Employee.EmployeeId,
            EmployeeCode = r.Employee.EmployeeCode,
            NameEn = r.Employee.NameEn,
            PossibleManagers = r.PossibleManagers
        }).ToList();
    }

    // For the validators.
    public static void MustBeValidReports<T>(this IRuleBuilderInitial<T, List<ReportChoice>> rule)
    {
        rule
            .Cascade(CascadeMode.Stop)
            .NotNull().WithMessage("Send an empty list when nobody has to be chosen.")
            .Must(reports => reports.All(r => r is not null)).WithMessage("One of the choices is empty.")
            .Must(reports => reports.Select(r => r.EmployeeId).Distinct().Count() == reports.Count).WithMessage("The same person is in the list twice.");
    }
}
