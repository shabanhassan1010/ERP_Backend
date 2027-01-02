#region
using System.Text.RegularExpressions;
using ErpSystem.Application.Common;
using ErpSystem.Application.Features.Notifications;
using ErpSystem.Application.Features.WorkDomains.DTOs;
using ErpSystem.Application.Interfaces;
using ErpSystem.Domain.Enums;
using ErpSystem.Domain.Exceptions;
using ErpSystem.Domain.Models.WorkDomains;
using MediatR;
using Microsoft.Extensions.Logging;
#endregion

namespace ErpSystem.Application.Features.WorkDomains.Commands;

// A new department is closed (IsActive = false). Opening it comes with the setup of its statuses and categories.
public class WorkDomainCommandHandler :
    IRequestHandler<CreateWorkDomainCommand, WorkDomainDetailsResponse>,
    IRequestHandler<UpdateWorkDomainCommand, WorkDomainDetailsResponse>,
    IRequestHandler<AddWorkDomainStaffCommand, WorkDomainDetailsResponse>,
    IRequestHandler<EndWorkDomainStaffCommand, WorkDomainDetailsResponse>
{
    #region Constructor
    private readonly IUnitOfWork _unitOfWork;
    private readonly WorkDomainAccess _access;
    private readonly Notifier _notifier;
    private readonly ICurrentUser _currentUser;
    private readonly TimeProvider _timeProvider;
    private readonly ILogger<WorkDomainCommandHandler> _logger;

    public WorkDomainCommandHandler(IUnitOfWork unitOfWork, WorkDomainAccess access, Notifier notifier, ICurrentUser currentUser, TimeProvider timeProvider,
                                    ILogger<WorkDomainCommandHandler> logger)
    {
        _unitOfWork = unitOfWork;
        _access = access;
        _notifier = notifier;
        _currentUser = currentUser;
        _timeProvider = timeProvider;
        _logger = logger;
    }
    #endregion

    #region The department and its switches
    // Only the system admin gets here: the controller checks the role.
    public async Task<WorkDomainDetailsResponse> Handle(CreateWorkDomainCommand request, CancellationToken cancellationToken)
    {
        var department = await _unitOfWork.Departments.FindAsync(request.DepartmentId, cancellationToken);
        var company = department is null ? null : await _unitOfWork.Companies.FindAsync(department.CompanyId, cancellationToken);
        if (department is not { IsActive: true } || company is not { IsActive: true })
            throw new BusinessException("The department and its company must be active.");

        var code = (request.Code.TrimToNull() ?? department.Code).ToUpperInvariant();   // it and IT are the same code
        if (!Regex.IsMatch(code, CreateWorkDomainCommandValidator.CodeRule))   // the code of a department may have 20 places, and a dash
            throw new BusinessException($"The code {code} does not fit in a ticket number. Type one of 2 to 10 English letters or digits.");
        if (await _unitOfWork.WorkDomains.ExistsForDepartmentAsync(department.DepartmentId, cancellationToken))
            throw new ConflictException("This department is in the list already.");
        if (await _unitOfWork.WorkDomains.CodeExistsAsync(code, cancellationToken))
            throw new ConflictException($"The code {code} is used by another department. Choose another one: it is the start of every ticket number.");

        var domain = new WorkDomain { Code = code, OwnerDepartmentId = department.DepartmentId, CompanyId = department.CompanyId };
        Fill(domain, request);
        _unitOfWork.WorkDomains.Add(domain);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        _logger.LogInformation("Work domain {Code} was added for department {DepartmentId} by login {UserId}.", code, department.DepartmentId, _currentUser.UserId);
        return await _access.GetAsync(domain.WorkDomainId, cancellationToken);
    }

    public async Task<WorkDomainDetailsResponse> Handle(UpdateWorkDomainCommand request, CancellationToken cancellationToken)
    {
        var domain = await _unitOfWork.WorkDomains.FindAsync(request.WorkDomainId, cancellationToken)
            ?? throw new NotFoundException("This department does not exist here.");
        Fill(domain, request);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return await _access.GetAsync(domain.WorkDomainId, cancellationToken);
    }
    #endregion

    #region Setup admin, triage and viewer
    public async Task<WorkDomainDetailsResponse> Handle(AddWorkDomainStaffCommand request, CancellationToken cancellationToken)
    {
        await _unitOfWork.ExecuteInTransactionAsync(async () =>
        {
            var domain = await _access.LockToEditStaffAsync(request.WorkDomainId, cancellationToken);

            // The rule of the list on the screen is also the rule of the save.
            var possible = await _unitOfWork.WorkDomains.GetPossibleStaffAsync(domain.DepartmentId, cancellationToken);
            if (possible.All(p => p.EmployeeId != request.EmployeeId))
                throw new BusinessException("Choose an active employee of the same department.");
            if (domain.Staff.Any(s => s.EmployeeId == request.EmployeeId && s.Role == request.Role))
                throw new ConflictException("This person has this role already.");

            _unitOfWork.WorkDomains.AddStaff(new WorkDomainStaff { WorkDomainId = domain.WorkDomainId, EmployeeId = request.EmployeeId, Role = request.Role, ValidFrom = Now() });
            await _unitOfWork.SaveChangesAsync(cancellationToken);

            await _notifier.ServiceRoleGivenAsync(domain.WorkDomainId, domain.NameEn, request.EmployeeId, request.Role, cancellationToken);
        }, cancellationToken);

        return await _access.GetAsync(request.WorkDomainId, cancellationToken);
    }

    public async Task<WorkDomainDetailsResponse> Handle(EndWorkDomainStaffCommand request, CancellationToken cancellationToken)
    {
        await _unitOfWork.ExecuteInTransactionAsync(async () =>
        {
            var domain = await _access.LockToEditStaffAsync(request.WorkDomainId, cancellationToken);
            if (domain.Staff.All(s => s.WorkDomainStaffId != request.StaffId))   // also a row of another department
                throw new ConflictException("This person does not have this role any more. Open the department again.");

            var row = (await _unitOfWork.WorkDomains.FindStaffAsync(request.StaffId, cancellationToken))!;
            if (domain.IsActive && row.Role == WorkDomainRole.Admin && domain.Staff.Count(s => s.Role == WorkDomainRole.Admin) == 1)
                throw new BusinessException("An open department needs a setup admin. Name another one first.");

            row.ValidTo = Now();   // the row stays as history
            await _unitOfWork.SaveChangesAsync(cancellationToken);

            await _notifier.ServiceRoleEndedAsync(domain.WorkDomainId, domain.NameEn, row.EmployeeId, row.Role, cancellationToken);
        }, cancellationToken);

        return await _access.GetAsync(request.WorkDomainId, cancellationToken);
    }
    #endregion

    #region Private Methods
    private DateTime Now() => _timeProvider.GetUtcNow().UtcDateTime;

    private static void Fill(WorkDomain domain, WorkDomainFields fields)
    {
        domain.NameEn = fields.NameEn.Trim();
        domain.NameAr = fields.NameAr.TrimToNull();
        domain.TicketsEnabled = fields.TicketsEnabled;
        domain.TasksEnabled = fields.TasksEnabled;
        domain.ProjectsEnabled = fields.ProjectsEnabled;
        domain.EvaluationEnabled = fields.EvaluationEnabled;
        domain.AllowSelfClaim = fields.AllowSelfClaim;
        domain.RequireReassignReason = fields.RequireReassignReason;
    }
    #endregion
}
