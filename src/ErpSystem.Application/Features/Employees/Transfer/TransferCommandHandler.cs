#region
using ErpSystem.Application.Features.Employees.DTOs;
using ErpSystem.Application.Features.Notifications;
using ErpSystem.Application.Features.Teams;
using ErpSystem.Application.Features.WorkDomains;
using ErpSystem.Application.Interfaces;
using ErpSystem.Domain.Enums;
using ErpSystem.Domain.Exceptions;
using ErpSystem.Domain.Models.Organisation;
using MediatR;
using Microsoft.Extensions.Logging;
#endregion

namespace ErpSystem.Application.Features.Employees.Transfer;

public class TransferCommandHandler :
    IRequestHandler<GetTransferQuery, PositionChangeResponse>,
    IRequestHandler<TransferEmployeeCommand, EmployeeStatusResponse>
{
    #region Fields
    private readonly IUnitOfWork _unitOfWork;
    private readonly TeamLeaver _teamLeaver;
    private readonly ServiceRoleLeaver _serviceRoleLeaver;
    private readonly EmployeeLocker _locker;
    private readonly TransferPlanner _planner;
    private readonly EmployeeCodeMaker _codeMaker;
    private readonly DepartmentLeads _departmentLeads;
    private readonly Notifier _notifier;
    private readonly ICurrentUser _currentUser;
    private readonly ILogger<TransferCommandHandler> _logger;
    #endregion

    #region Constructor
    public TransferCommandHandler(IUnitOfWork unitOfWork, TeamLeaver teamLeaver, ServiceRoleLeaver serviceRoleLeaver, EmployeeLocker locker, TransferPlanner planner, EmployeeCodeMaker codeMaker, DepartmentLeads departmentLeads,
                                  Notifier notifier, ICurrentUser currentUser, ILogger<TransferCommandHandler> logger)
    {
        _unitOfWork = unitOfWork;
        _teamLeaver = teamLeaver;
        _serviceRoleLeaver = serviceRoleLeaver;
        _locker = locker;
        _planner = planner;
        _codeMaker = codeMaker;
        _departmentLeads = departmentLeads;
        _notifier = notifier;
        _currentUser = currentUser;
        _logger = logger;
    }
    #endregion

    // Step 1: show HR what would happen.
    public async Task<PositionChangeResponse> Handle(GetTransferQuery request, CancellationToken cancellationToken)
    {
        var employee = await _unitOfWork.Employees.FindAsync(request.EmployeeId, cancellationToken)
            ?? throw new NotFoundException("This employee does not exist.");
        var plan = await _planner.MakeAsync(employee, request.DepartmentId, request.JobTitleId, cancellationToken);

        return new PositionChangeResponse
        {
            NewPositionLevel = plan.JobTitle.PositionLevel,
            PossibleManagers = plan.PossibleManagers,
            Reports = ReportMoves.ToResponse(plan.Reports),
            WaitingEmployees = plan.Waiting.Select(ReportMoves.ToMoved).ToList()
        };
    }

    // Step 2: do it. All of it or nothing.
    public async Task<EmployeeStatusResponse> Handle(TransferEmployeeCommand request, CancellationToken cancellationToken)
    {
        List<Employee> moved = [];
        await _unitOfWork.ExecuteInTransactionAsync(async () =>
        {
            // 1. Nobody else changes these two departments now. The plan is made again, because it may be different from what HR saw.
            var employee = await _locker.FindAndLockAsync(request.EmployeeId, cancellationToken, otherDepartmentId: request.DepartmentId);
            var plan = await _planner.MakeAsync(employee, request.DepartmentId, request.JobTitleId, cancellationToken);
            var workedHereFrom = await _unitOfWork.Employees.GetWorksHereFromAsync(employee.EmployeeId, cancellationToken);
            if (request.TransferredOn < workedHereFrom)
                throw new BusinessException($"The day of the transfer can't be before {workedHereFrom:yyyy-MM-dd}, the day this employee started in the current department.");
            var newManager = ReportingLine.Choose(plan.PossibleManagers, request.ManagerEmployeeId)!;   // never null: only an owner has no manager
            var newManagers = ReportMoves.Choose(plan.Reports, request.Reports);

            // 2. The people who stay behind. First, because the database refuses a new position while somebody is under the old one.
            foreach (var report in plan.Reports)
                ReportMoves.SetManager(report.Employee, newManagers[report.Employee.EmployeeId]);
            await PutUnderTheOwnerAsync(employee.CompanyId, plan.FormerReports, cancellationToken);
            await _unitOfWork.SaveChangesAsync(cancellationToken);

            // 3. The person. The record, the login and its roles stay as they are.
            var oldDepartmentId = employee.DepartmentId;
            _unitOfWork.Employees.AddTransfer(new EmployeeTransfer
            {
                EmployeeId = employee.EmployeeId,
                OldEmployeeCode = employee.EmployeeCode,
                FromDepartmentId = oldDepartmentId,
                ToDepartmentId = plan.Department.DepartmentId,
                TransferredOn = request.TransferredOn!.Value
            });
            employee.EmployeeCode = await _codeMaker.MakeAsync(plan.Department, cancellationToken);
            employee.CompanyId = plan.Department.CompanyId;
            employee.DepartmentId = plan.Department.DepartmentId;
            employee.JobTitleId = plan.JobTitle.JobTitleId;
            employee.PositionLevel = plan.JobTitle.PositionLevel;
            ReportMoves.SetManager(employee, newManager);
            await _unitOfWork.SaveChangesAsync(cancellationToken);

            // 4. The people who were waiting in the new department.
            var self = new PossibleManagerResponse { EmployeeId = employee.EmployeeId, PositionLevel = employee.PositionLevel };
            foreach (var person in plan.Waiting)
                ReportMoves.SetManager(person, self);
            await _unitOfWork.SaveChangesAsync(cancellationToken);

            // 5. Who leads the old department, and the new one.
            await _departmentLeads.UpdateAsync(oldDepartmentId, cancellationToken);
            await _departmentLeads.UpdateAsync(employee.DepartmentId, cancellationToken);
            await _teamLeaver.LeaveAllAsync(employee, MembershipEndReason.LeftDepartment, cancellationToken);
            await _serviceRoleLeaver.EndRolesOutsideTheDepartmentAsync(employee, cancellationToken);

            // 6. Who is told.
            moved = [.. plan.Reports.Select(r => r.Employee), .. plan.Waiting];
            await _notifier.TransferredAsync(employee, plan.Department.NameEn, plan.JobTitle.NameEn, newManager, moved, cancellationToken);
        }, cancellationToken);

        _logger.LogInformation("Employee {EmployeeId} was moved to department {DepartmentId} by login {UserId}.", request.EmployeeId, request.DepartmentId, _currentUser.UserId);
        return new EmployeeStatusResponse
        {
            Employee = (await _unitOfWork.Employees.GetAsync(request.EmployeeId, cancellationToken))!,
            MovedEmployees = moved.Select(ReportMoves.ToMoved).ToList()
        };
    }

    #region Private Methods
    // People who left the company. They must not follow this person into another department, and HR chooses again if they come back.
    private async Task PutUnderTheOwnerAsync(int companyId, List<Employee> people, CancellationToken cancellationToken)
    {
        if (people.Count == 0)
            return;

        var owner = await _unitOfWork.Employees.GetActiveOwnerAsync(companyId, cancellationToken)
            ?? throw new BusinessException("Record the owner of this company first.");
        foreach (var person in people)
            ReportMoves.SetManager(person, owner);
    }
    #endregion
}
