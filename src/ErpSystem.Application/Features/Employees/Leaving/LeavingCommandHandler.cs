#region
using ErpSystem.Application.Features.Employees.DTOs;
using ErpSystem.Application.Features.Notifications;
using ErpSystem.Application.Features.Teams;
using ErpSystem.Application.Features.WorkDomains;
using ErpSystem.Application.Features.Users;
using ErpSystem.Application.Interfaces;
using ErpSystem.Domain.Enums;
using ErpSystem.Domain.Exceptions;
using ErpSystem.Domain.Models.Organisation;
using MediatR;
using Microsoft.Extensions.Logging;
#endregion

namespace ErpSystem.Application.Features.Employees.Leaving;

public class LeavingCommandHandler :
    IRequestHandler<GetLeavingQuery, LeavingResponse>,
    IRequestHandler<DeactivateEmployeeCommand, EmployeeStatusResponse>
{
    #region Fields
    private readonly IUnitOfWork _unitOfWork;
    private readonly TeamLeaver _teamLeaver;
    private readonly ServiceRoleLeaver _serviceRoleLeaver;
    private readonly EmployeeLocker _locker;
    private readonly ReportingLine _reportingLine;
    private readonly DepartmentLeads _departmentLeads;
    private readonly LoginCloser _loginCloser;
    private readonly Notifier _notifier;
    private readonly ICurrentUser _currentUser;
    private readonly ILogger<LeavingCommandHandler> _logger;
    #endregion

    #region Constructor
    public LeavingCommandHandler(IUnitOfWork unitOfWork, TeamLeaver teamLeaver, ServiceRoleLeaver serviceRoleLeaver, EmployeeLocker locker, ReportingLine reportingLine, DepartmentLeads departmentLeads, LoginCloser loginCloser,
                                 Notifier notifier, ICurrentUser currentUser, ILogger<LeavingCommandHandler> logger)
    {
        _unitOfWork = unitOfWork;
        _teamLeaver = teamLeaver;
        _serviceRoleLeaver = serviceRoleLeaver;
        _locker = locker;
        _reportingLine = reportingLine;
        _departmentLeads = departmentLeads;
        _loginCloser = loginCloser;
        _notifier = notifier;
        _currentUser = currentUser;
        _logger = logger;
    }
    #endregion

    // Step 1: show HR the people who need a new manager.
    public async Task<LeavingResponse> Handle(GetLeavingQuery request, CancellationToken cancellationToken)
    {
        var employee = await FindAsync(request.EmployeeId, cancellationToken);
        CheckCanLeave(employee);
        return new LeavingResponse { Reports = ReportMoves.ToResponse(await GetReportsAsync(employee, cancellationToken)) };
    }

    // Step 2: do it. All of it or nothing. The record is never deleted.
    public async Task<EmployeeStatusResponse> Handle(DeactivateEmployeeCommand request, CancellationToken cancellationToken)
    {
        List<Employee> moved = [];
        await _unitOfWork.ExecuteInTransactionAsync(async () =>
        {
            // 1. Nobody else changes the admins or this department now. Everything is read again after the locks.
            await _unitOfWork.Users.WaitForOtherAdminChangesAsync(cancellationToken);
            var employee = await _locker.FindAndLockAsync(request.EmployeeId, cancellationToken);
            CheckCanLeave(employee);
            var startedOn = await _unitOfWork.Employees.GetWorksHereFromAsync(employee.EmployeeId, cancellationToken);
            if (request.LeftOn < startedOn)
                throw new BusinessException($"The last working day can't be before {startedOn:yyyy-MM-dd}, the day this employee started in the current department.");

            // 2. The people under this person go to their new managers.
            var reports = await GetReportsAsync(employee, cancellationToken);
            var newManagers = ReportMoves.Choose(reports, request.Reports);
            foreach (var report in reports)
                ReportMoves.SetManager(report.Employee, newManagers[report.Employee.EmployeeId]);
            moved = reports.Select(r => r.Employee).ToList();

            // 3. The person. The code, the job title and the last manager stay in the record.
            employee.IsActive = false;
            _unitOfWork.Employees.AddExit(new EmployeeExit { EmployeeId = employee.EmployeeId, LeftOn = request.LeftOn!.Value });
            await _unitOfWork.SaveChangesAsync(cancellationToken);

            await _departmentLeads.UpdateAsync(employee.DepartmentId, cancellationToken);   // the place of the manager is free now
            await _teamLeaver.LeaveAllAsync(employee, MembershipEndReason.Terminated, cancellationToken);
            await _serviceRoleLeaver.EndRolesOutsideTheDepartmentAsync(employee, cancellationToken);

            // 4. The login. After the save, because from then on no admin can link a login to this person.
            var loginId = await _unitOfWork.Employees.GetLoginIdAsync(employee.EmployeeId, cancellationToken);
            if (loginId is not null)
                await _loginCloser.CloseAsync(loginId.Value, cancellationToken);

            await _notifier.ManagerChangedAsync(moved, cancellationToken);
        }, cancellationToken);

        _logger.LogInformation("Employee {EmployeeId} was deactivated by login {UserId}.", request.EmployeeId, _currentUser.UserId);
        return new EmployeeStatusResponse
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

    private void CheckCanLeave(Employee employee)
    {
        if (!employee.IsActive)
            throw new BusinessException("This employee is not active already.");
        if (employee.PositionLevel == PositionLevel.Owner)
            throw new BusinessException("The owner of a company can't leave from here. Open the company and choose \"Change owner\".");
        if (employee.UserId == _currentUser.UserId)
            throw new BusinessException("You can't deactivate yourself. Somebody else in HR does it.");
    }

    private async Task<List<ReportToMove>> GetReportsAsync(Employee employee, CancellationToken cancellationToken)
    {
        List<ReportToMove> reports = [];
        foreach (var report in (await _unitOfWork.Employees.FindReportsAsync(employee.EmployeeId, cancellationToken)).Where(r => r.IsActive))
        {
            var possible = await _reportingLine.GetPossibleManagersAsync(report.CompanyId, report.DepartmentId, report.PositionLevel, cancellationToken, withoutId: employee.EmployeeId);
            reports.Add(new ReportToMove(report, possible));
        }
        return reports;
    }
    #endregion
}
