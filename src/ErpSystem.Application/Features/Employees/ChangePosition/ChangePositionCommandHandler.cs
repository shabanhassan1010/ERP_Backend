#region
using ErpSystem.Application.Features.Employees.DTOs;
using ErpSystem.Application.Features.Notifications;
using ErpSystem.Application.Interfaces;
using ErpSystem.Domain.Enums;
using ErpSystem.Domain.Exceptions;
using ErpSystem.Domain.Models.Organisation;
using FluentValidation;
using FluentValidation.Results;
using MediatR;
#endregion

namespace ErpSystem.Application.Features.Employees.ChangePosition;

public class ChangePositionCommandHandler :
    IRequestHandler<GetPositionChangeQuery, PositionChangeResponse>,
    IRequestHandler<ChangePositionCommand, ChangePositionResponse>
{
    #region Constructor
    private readonly IUnitOfWork _unitOfWork;
    private readonly PositionChangePlanner _planner;
    private readonly DepartmentLeads _departmentLeads;
    private readonly Notifier _notifier;

    public ChangePositionCommandHandler(IUnitOfWork unitOfWork, PositionChangePlanner planner, DepartmentLeads departmentLeads, Notifier notifier)
    {
        _unitOfWork = unitOfWork;
        _planner = planner;
        _departmentLeads = departmentLeads;
        _notifier = notifier;
    }
    #endregion

    // Step 1: show HR what would happen.
    public async Task<PositionChangeResponse> Handle(GetPositionChangeQuery request, CancellationToken cancellationToken)
    {
        var employee = await FindAsync(request.EmployeeId, cancellationToken);
        var plan = await _planner.MakeAsync(employee, request.JobTitleId, cancellationToken);

        return new PositionChangeResponse
        {
            NewPositionLevel = plan.JobTitle.PositionLevel,
            PossibleManagers = plan.PossibleManagers,
            Reports = plan.Reports.Select(r => new ReportToMoveResponse
            {
                EmployeeId = r.Employee.EmployeeId,
                EmployeeCode = r.Employee.EmployeeCode,
                NameEn = r.Employee.NameEn,
                PossibleManagers = r.PossibleManagers
            }).ToList(),
            WaitingEmployees = plan.Waiting.Select(ToMoved).ToList()
        };
    }

    // Step 2: do it. All of it or nothing.
    public async Task<ChangePositionResponse> Handle(ChangePositionCommand request, CancellationToken cancellationToken)
    {
        var departmentId = (await _unitOfWork.Employees.GetAsync(request.EmployeeId, cancellationToken)
            ?? throw new NotFoundException("This employee does not exist.")).DepartmentId;

        List<Employee> moved = [];
        await _unitOfWork.ExecuteInTransactionAsync(async () =>
        {
            // 1. Nobody else changes this department now. The plan is made again, because it may be different from what HR saw.
            await _unitOfWork.Departments.LockAsync(departmentId, cancellationToken);
            var employee = await FindAsync(request.EmployeeId, cancellationToken);
            var plan = await _planner.MakeAsync(employee, request.JobTitleId, cancellationToken);

            // 2. Every choice is checked before anything is written.
            var newManager = ReportingLine.Choose(plan.PossibleManagers, request.ManagerEmployeeId)!;   // never null: only an owner has no manager
            var oldManagerId = employee.ManagerEmployeeId;
            var newManagers = ChooseForReports(plan, request.Reports);

            // 3. The database refuses a new position while people are under the old one. So they wait under the owner for a moment.
            await ParkUnderTheOwnerAsync(employee.CompanyId, [.. plan.Reports.Select(r => r.Employee), .. plan.FormerReports], cancellationToken);

            // 4. The person. The code and the login role stay as they are.
            employee.JobTitleId = plan.JobTitle.JobTitleId;
            employee.PositionLevel = plan.JobTitle.PositionLevel;
            SetManager(employee, newManager);
            await _unitOfWork.SaveChangesAsync(cancellationToken);

            // 5. The others.
            var self = new PossibleManagerResponse { EmployeeId = employee.EmployeeId, PositionLevel = employee.PositionLevel };
            foreach (var report in plan.Reports)
                SetManager(report.Employee, newManagers[report.Employee.EmployeeId]);
            foreach (var person in plan.Waiting)
                SetManager(person, self);
            foreach (var person in plan.FormerReports.Where(p => p.PositionLevel > employee.PositionLevel))
                SetManager(person, self);   // people who left keep their last manager when that is still possible
            await _unitOfWork.SaveChangesAsync(cancellationToken);

            await _departmentLeads.UpdateAsync(departmentId, cancellationToken);

            // 6. Who is told.
            moved = [.. plan.Reports.Select(r => r.Employee).Where(e => e.ManagerEmployeeId != employee.EmployeeId), .. plan.Waiting];
            await _notifier.PositionChangedAsync(employee, plan.JobTitle.NameEn, newManager, oldManagerId != newManager.EmployeeId, moved, cancellationToken);
        }, cancellationToken);

        return new ChangePositionResponse
        {
            Employee = (await _unitOfWork.Employees.GetAsync(request.EmployeeId, cancellationToken))!,
            MovedEmployees = moved.Select(ToMoved).ToList()
        };
    }

    #region Private Methods
    private async Task<Employee> FindAsync(int employeeId, CancellationToken cancellationToken)
    {
        return await _unitOfWork.Employees.FindAsync(employeeId, cancellationToken)
            ?? throw new NotFoundException("This employee does not exist.");
    }

    // The new manager of each person who was under the employee. One possible name is taken by itself; more names need the choice of HR.
    private static Dictionary<int, PossibleManagerResponse> ChooseForReports(PositionChangePlan plan, List<ReportChoice> choices)
    {
        if (choices.Any(c => plan.Reports.All(r => r.Employee.EmployeeId != c.EmployeeId)))
            throw new ConflictException("The people under this employee have changed. Open the form again.");

        var result = new Dictionary<int, PossibleManagerResponse>();
        List<ValidationFailure> missing = [];
        foreach (var (report, possible) in plan.Reports)
        {
            var chosenId = choices.Find(c => c.EmployeeId == report.EmployeeId)?.ManagerEmployeeId;
            if (chosenId is null && possible.Count > 1)
                missing.Add(new ValidationFailure("Reports", $"Choose who {report.NameEn} reports to."));
            else
                result[report.EmployeeId] = ReportingLine.Choose(possible, chosenId)!;
        }

        return missing.Count == 0 ? result : throw new ValidationException(missing);
    }

    private async Task ParkUnderTheOwnerAsync(int companyId, List<Employee> people, CancellationToken cancellationToken)
    {
        if (people.Count == 0)
            return;

        var owner = await _unitOfWork.Employees.GetActiveOwnerAsync(companyId, cancellationToken)
            ?? throw new BusinessException("Record the owner of this company first.");
        foreach (var person in people)
            SetManager(person, owner);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }

    private static void SetManager(Employee employee, PossibleManagerResponse manager)
    {
        employee.ManagerEmployeeId = manager.EmployeeId;
        employee.ManagerLevel = manager.PositionLevel;
    }

    private static MovedEmployeeResponse ToMoved(Employee employee)
    {
        return new MovedEmployeeResponse { EmployeeId = employee.EmployeeId, EmployeeCode = employee.EmployeeCode, NameEn = employee.NameEn };
    }
    #endregion
}
