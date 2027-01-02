#region
using ErpSystem.Application.Features.Departments.DTOs;
using ErpSystem.Application.Features.Employees;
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

namespace ErpSystem.Application.Features.Companies.ChangeOwner;

public class ChangeOwnerCommandHandler :
    IRequestHandler<GetOwnerChangeQuery, OwnerChangeResponse>,
    IRequestHandler<ChangeOwnerCommand, ChangeOwnerResponse>
{
    #region Fields
    private readonly IUnitOfWork _unitOfWork;
    private readonly TeamLeaver _teamLeaver;
    private readonly ServiceRoleLeaver _serviceRoleLeaver;
    private readonly ReportingLine _reportingLine;
    private readonly DepartmentLeads _departmentLeads;
    private readonly EmployeeCodeMaker _codeMaker;
    private readonly LoginCloser _loginCloser;
    private readonly Notifier _notifier;
    private readonly ICurrentUser _currentUser;
    private readonly ILogger<ChangeOwnerCommandHandler> _logger;
    #endregion

    #region Constructor
    public ChangeOwnerCommandHandler(IUnitOfWork unitOfWork, TeamLeaver teamLeaver, ServiceRoleLeaver serviceRoleLeaver, ReportingLine reportingLine, DepartmentLeads departmentLeads, EmployeeCodeMaker codeMaker,
                                     LoginCloser loginCloser, Notifier notifier, ICurrentUser currentUser, ILogger<ChangeOwnerCommandHandler> logger)
    {
        _unitOfWork = unitOfWork;
        _teamLeaver = teamLeaver;
        _serviceRoleLeaver = serviceRoleLeaver;
        _reportingLine = reportingLine;
        _departmentLeads = departmentLeads;
        _codeMaker = codeMaker;
        _loginCloser = loginCloser;
        _notifier = notifier;
        _currentUser = currentUser;
        _logger = logger;
    }
    #endregion

    // Step 1: show HR what would happen.
    public async Task<OwnerChangeResponse> Handle(GetOwnerChangeQuery request, CancellationToken cancellationToken)
    {
        var plan = await MakePlanAsync(request.CompanyId, request.EmployeeId, cancellationToken);
        return new OwnerChangeResponse
        {
            OldOwner = ToPerson(plan.OldOwner),
            NewOwner = ToPerson(plan.NewOwner),
            JobTitleName = plan.JobTitle.NameEn,
            DepartmentName = plan.Department.NameEn,
            GetsNewCode = plan.NewOwner.DepartmentId != plan.Department.DepartmentId,
            Reports = ReportMoves.ToResponse(plan.Reports),
            MovedEmployees = plan.UnderOldOwner.Where(e => e.IsActive).Select(ReportMoves.ToMoved).ToList()
        };
    }

    // Step 2: do it. All of it or nothing.
    public async Task<ChangeOwnerResponse> Handle(ChangeOwnerCommand request, CancellationToken cancellationToken)
    {
        int oldOwnerId = 0;
        List<Employee> moved = [];
        await _unitOfWork.ExecuteInTransactionAsync(async () =>
        {
            // 1. Nobody else changes the admins or the people of this company now. Every department, because its manager reports to the owner.
            await _unitOfWork.Users.WaitForOtherAdminChangesAsync(cancellationToken);
            await _unitOfWork.Departments.LockAllAsync(request.CompanyId, cancellationToken);
            var plan = await MakePlanAsync(request.CompanyId, request.EmployeeId, cancellationToken);
            var (oldOwner, newOwner) = (plan.OldOwner, plan.NewOwner);
            var newManagers = ReportMoves.Choose(plan.Reports, request.Reports);
            await CheckDayAsync(oldOwner, request.ChangedOn!.Value, cancellationToken);
            await CheckDayAsync(newOwner, request.ChangedOn!.Value, cancellationToken);

            // 2. The old owner leaves. First, because the database accepts one active owner for each company.
            oldOwnerId = oldOwner.EmployeeId;
            oldOwner.IsActive = false;
            _unitOfWork.Employees.AddExit(new EmployeeExit { EmployeeId = oldOwnerId, LeftOn = request.ChangedOn.Value });

            // 3. Nobody may be under the new owner while the position changes, so for a moment they all go under the old one.
            foreach (var person in plan.UnderNewOwner)
                ReportMoves.SetManager(person, ToPerson(oldOwner));
            await _unitOfWork.SaveChangesAsync(cancellationToken);

            // 4. The new owner. The record, the login and its roles stay as they are.
            var oldDepartmentId = newOwner.DepartmentId;
            await PromoteAsync(newOwner, plan, request.ChangedOn.Value, cancellationToken);
            await _unitOfWork.SaveChangesAsync(cancellationToken);

            // 5. Everybody else. Also those who left the company: they had the old owner, or the new one, as their last manager.
            var owner = ToPerson(newOwner);
            foreach (var person in plan.UnderOldOwner.Concat(plan.UnderNewOwner))
                ReportMoves.SetManager(person, newManagers.GetValueOrDefault(person.EmployeeId, owner));
            await _unitOfWork.SaveChangesAsync(cancellationToken);
            await _departmentLeads.UpdateAsync(oldDepartmentId, cancellationToken);   // the place there is free now
            await _teamLeaver.LeaveAllAsync(newOwner, MembershipEndReason.RoleChanged, cancellationToken);
            foreach (var person in new[] { oldOwner, newOwner })
                await _serviceRoleLeaver.EndRolesOutsideTheDepartmentAsync(person, cancellationToken);

            // 6. The login of the old owner. After the save, because from then on no admin can link a login to this person.
            var loginId = await _unitOfWork.Employees.GetLoginIdAsync(oldOwnerId, cancellationToken);
            if (loginId is not null)
                await _loginCloser.CloseAsync(loginId.Value, cancellationToken);

            // 7. Who is told. Not the people who were under the new owner before, and still are.
            moved = [.. plan.UnderOldOwner.Where(e => e.IsActive), .. plan.Reports.Select(r => r.Employee).Where(e => e.ManagerEmployeeId != newOwner.EmployeeId)];
            await _notifier.OwnerChangedAsync(newOwner, plan.Department.CompanyName, moved, cancellationToken);
        }, cancellationToken);

        _logger.LogInformation("Employee {EmployeeId} is the owner of company {CompanyId} now, saved by login {UserId}.", request.EmployeeId, request.CompanyId, _currentUser.UserId);
        return new ChangeOwnerResponse
        {
            NewOwner = (await _unitOfWork.Employees.GetAsync(request.EmployeeId, cancellationToken))!,
            OldOwner = (await _unitOfWork.Employees.GetAsync(oldOwnerId, cancellationToken))!,
            MovedEmployees = moved.Select(ReportMoves.ToMoved).ToList()
        };
    }

    #region Private Methods
    private sealed record Plan(Employee OldOwner, Employee NewOwner, JobTitle JobTitle, DepartmentResponse Department,
                               List<Employee> UnderOldOwner, List<Employee> UnderNewOwner, List<ReportToMove> Reports);

    // Checks the rules and finds everybody who is touched. Both steps use it, so what HR sees is what is saved.
    private async Task<Plan> MakePlanAsync(int companyId, int newOwnerId, CancellationToken cancellationToken)
    {
        // 1. The two people.
        if (await _unitOfWork.Companies.GetAsync(companyId, cancellationToken) is null)
            throw new NotFoundException("This company does not exist.");
        var ownerId = (await _unitOfWork.Employees.GetActiveOwnerAsync(companyId, cancellationToken))?.EmployeeId
            ?? throw new BusinessException("This company has no owner yet. Add the owner as a new employee.");
        if (ownerId == newOwnerId)
            throw new BusinessException("This employee is the owner already.");

        var newOwner = await _unitOfWork.Employees.FindAsync(newOwnerId, cancellationToken);
        if (newOwner is null || !newOwner.IsActive || newOwner.CompanyId != companyId)
            throw new BusinessException("Choose an active employee of this company.");
        var oldOwner = (await _unitOfWork.Employees.FindAsync(ownerId, cancellationToken))!;
        if (oldOwner.UserId == _currentUser.UserId)
            throw new BusinessException("You can't deactivate yourself. Somebody else in HR does it.");

        // 2. The people under the new owner until now. The rule is the same as when somebody leaves, but where it says "the owner", that is the new one.
        var underNewOwner = await _unitOfWork.Employees.FindReportsAsync(newOwnerId, cancellationToken);
        List<ReportToMove> reports = [];
        foreach (var report in underNewOwner.Where(r => r.IsActive))
        {
            var possible = await _reportingLine.GetPossibleManagersAsync(companyId, report.DepartmentId, report.PositionLevel, cancellationToken, withoutId: newOwnerId);
            if (possible[0].EmployeeId == ownerId)
                possible = [ToPerson(newOwner, PositionLevel.Owner)];
            reports.Add(new ReportToMove(report, possible));
        }

        var underOldOwner = (await _unitOfWork.Employees.FindReportsAsync(ownerId, cancellationToken)).Where(e => e.EmployeeId != newOwnerId).ToList();
        return new Plan(oldOwner, newOwner, (await _unitOfWork.JobTitles.FindAsync(oldOwner.JobTitleId, cancellationToken))!,
            (await _unitOfWork.Departments.GetAsync(oldOwner.DepartmentId, cancellationToken))!, underOldOwner, underNewOwner, reports);
    }

    private async Task CheckDayAsync(Employee employee, DateOnly day, CancellationToken cancellationToken)
    {
        var startedOn = await _unitOfWork.Employees.GetWorksHereFromAsync(employee.EmployeeId, cancellationToken);
        if (day < startedOn)
            throw new BusinessException($"The day can't be before {startedOn:yyyy-MM-dd}, the day {employee.NameEn} started in the current department.");
    }

    // The new owner takes the place of the old one: the same job title, and the same department. Another department means another code, as in a transfer.
    private async Task PromoteAsync(Employee newOwner, Plan plan, DateOnly day, CancellationToken cancellationToken)
    {
        if (newOwner.DepartmentId != plan.Department.DepartmentId)
        {
            _unitOfWork.Employees.AddTransfer(new EmployeeTransfer
            {
                EmployeeId = newOwner.EmployeeId,
                OldEmployeeCode = newOwner.EmployeeCode,
                FromDepartmentId = newOwner.DepartmentId,
                ToDepartmentId = plan.Department.DepartmentId,
                TransferredOn = day
            });
            newOwner.EmployeeCode = await _codeMaker.MakeAsync(plan.Department, cancellationToken);
            newOwner.DepartmentId = plan.Department.DepartmentId;
        }

        newOwner.JobTitleId = plan.JobTitle.JobTitleId;
        newOwner.PositionLevel = PositionLevel.Owner;
        newOwner.ManagerEmployeeId = null;   // nobody is above the owner
        newOwner.ManagerLevel = null;
    }

    private static PossibleManagerResponse ToPerson(Employee employee, PositionLevel? level = null)
    {
        return new PossibleManagerResponse
        {
            EmployeeId = employee.EmployeeId,
            EmployeeCode = employee.EmployeeCode,
            NameEn = employee.NameEn,
            PositionLevel = level ?? employee.PositionLevel
        };
    }
    #endregion
}
