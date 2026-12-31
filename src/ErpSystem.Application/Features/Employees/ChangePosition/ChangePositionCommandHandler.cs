#region
using ErpSystem.Application.Features.Employees.DTOs;
using ErpSystem.Application.Features.Notifications;
using ErpSystem.Application.Features.Teams;
using ErpSystem.Application.Interfaces;
using ErpSystem.Domain.Enums;
using ErpSystem.Domain.Exceptions;
using ErpSystem.Domain.Models.Organisation;
using MediatR;
#endregion

namespace ErpSystem.Application.Features.Employees.ChangePosition;

public class ChangePositionCommandHandler :
    IRequestHandler<GetPositionChangeQuery, PositionChangeResponse>,
    IRequestHandler<ChangePositionCommand, ChangePositionResponse>
{
    #region Constructor
    private readonly IUnitOfWork _unitOfWork;
    private readonly TeamLeaver _teamLeaver;
    private readonly EmployeeLocker _locker;
    private readonly PositionChangePlanner _planner;
    private readonly DepartmentLeads _departmentLeads;
    private readonly Notifier _notifier;

    public ChangePositionCommandHandler(IUnitOfWork unitOfWork, TeamLeaver teamLeaver, EmployeeLocker locker, PositionChangePlanner planner, DepartmentLeads departmentLeads, Notifier notifier)
    {
        _unitOfWork = unitOfWork;
        _teamLeaver = teamLeaver;
        _locker = locker;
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
            Reports = ReportMoves.ToResponse(plan.Reports),
            WaitingEmployees = plan.Waiting.Select(ReportMoves.ToMoved).ToList()
        };
    }

    // Step 2: do it. All of it or nothing.
    public async Task<ChangePositionResponse> Handle(ChangePositionCommand request, CancellationToken cancellationToken)
    {
        List<Employee> moved = [];
        await _unitOfWork.ExecuteInTransactionAsync(async () =>
        {
            // 1. Nobody else changes this department now. The plan is made again, because it may be different from what HR saw.
            var employee = await _locker.FindAndLockAsync(request.EmployeeId, cancellationToken);
            var plan = await _planner.MakeAsync(employee, request.JobTitleId, cancellationToken);

            // 2. Every choice is checked before anything is written.
            var newManager = ReportingLine.Choose(plan.PossibleManagers, request.ManagerEmployeeId)!;   // never null: only an owner has no manager
            var oldManagerId = employee.ManagerEmployeeId;
            var newManagers = ReportMoves.Choose(plan.Reports, request.Reports);

            // 3. The database refuses a new position while people are under the old one. So they wait under the owner for a moment.
            await ParkUnderTheOwnerAsync(employee.CompanyId, [.. plan.Reports.Select(r => r.Employee), .. plan.FormerReports], cancellationToken);

            // 4. The person. The code and the login role stay as they are.
            employee.JobTitleId = plan.JobTitle.JobTitleId;
            employee.PositionLevel = plan.JobTitle.PositionLevel;
            ReportMoves.SetManager(employee, newManager);
            await _unitOfWork.SaveChangesAsync(cancellationToken);

            // 5. The others.
            var self = new PossibleManagerResponse { EmployeeId = employee.EmployeeId, PositionLevel = employee.PositionLevel };
            foreach (var report in plan.Reports)
                ReportMoves.SetManager(report.Employee, newManagers[report.Employee.EmployeeId]);
            foreach (var person in plan.Waiting)
                ReportMoves.SetManager(person, self);
            foreach (var person in plan.FormerReports.Where(p => p.PositionLevel > employee.PositionLevel))
                ReportMoves.SetManager(person, self);   // people who left keep their last manager when that is still possible
            await _unitOfWork.SaveChangesAsync(cancellationToken);

            await _departmentLeads.UpdateAsync(employee.DepartmentId, cancellationToken);
            if (employee.PositionLevel == PositionLevel.Manager)   // the manager of a department is not in its teams
                await _teamLeaver.LeaveAllAsync(employee, MembershipEndReason.RoleChanged, cancellationToken);

            // 6. Who is told.
            moved = [.. plan.Reports.Select(r => r.Employee).Where(e => e.ManagerEmployeeId != employee.EmployeeId), .. plan.Waiting];
            await _notifier.PositionChangedAsync(employee, plan.JobTitle.NameEn, newManager, oldManagerId != newManager.EmployeeId, moved, cancellationToken);
        }, cancellationToken);

        return new ChangePositionResponse
        {
            Employee = (await _unitOfWork.Employees.GetAsync(request.EmployeeId, cancellationToken))!,
            MovedEmployees = moved.Select(ReportMoves.ToMoved).ToList()
        };
    }

    #region Private Methods
    private async Task<Employee> FindAsync(int employeeId, CancellationToken cancellationToken)
    {
        return await _unitOfWork.Employees.FindAsync(employeeId, cancellationToken)
            ?? throw new NotFoundException("This employee does not exist.");
    }

    private async Task ParkUnderTheOwnerAsync(int companyId, List<Employee> people, CancellationToken cancellationToken)
    {
        if (people.Count == 0)
            return;

        var owner = await _unitOfWork.Employees.GetActiveOwnerAsync(companyId, cancellationToken)
            ?? throw new BusinessException("Record the owner of this company first.");
        foreach (var person in people)
            ReportMoves.SetManager(person, owner);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }
    #endregion
}
