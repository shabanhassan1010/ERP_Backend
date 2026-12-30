#region
using ErpSystem.Application.Features.Employees.DTOs;
using ErpSystem.Application.Features.Notifications;
using ErpSystem.Application.Interfaces;
using ErpSystem.Domain.Enums;
using ErpSystem.Domain.Exceptions;
using ErpSystem.Domain.Models.Organisation;
using MediatR;
using Microsoft.Extensions.Logging;
#endregion

namespace ErpSystem.Application.Features.Employees.Returning;

public class ReturningCommandHandler :
    IRequestHandler<GetReturningQuery, ReturningResponse>,
    IRequestHandler<ActivateEmployeeCommand, EmployeeStatusResponse>
{
    #region Fields
    private readonly IUnitOfWork _unitOfWork;
    private readonly ReportingLine _reportingLine;
    private readonly DepartmentLeads _departmentLeads;
    private readonly Notifier _notifier;
    private readonly ICurrentUser _currentUser;
    private readonly ILogger<ReturningCommandHandler> _logger;
    #endregion

    #region Constructor
    public ReturningCommandHandler(IUnitOfWork unitOfWork, ReportingLine reportingLine, DepartmentLeads departmentLeads, Notifier notifier,
                                   ICurrentUser currentUser, ILogger<ReturningCommandHandler> logger)
    {
        _unitOfWork = unitOfWork;
        _reportingLine = reportingLine;
        _departmentLeads = departmentLeads;
        _notifier = notifier;
        _currentUser = currentUser;
        _logger = logger;
    }
    #endregion

    // Step 1: show HR who fits as the manager.
    public async Task<ReturningResponse> Handle(GetReturningQuery request, CancellationToken cancellationToken)
    {
        var employee = await FindAsync(request.EmployeeId, cancellationToken);
        await CheckCanReturnAsync(employee, cancellationToken);
        var exit = await _unitOfWork.Employees.FindOpenExitAsync(employee.EmployeeId, cancellationToken);
        var waiting = await GetWaitingAsync(employee, cancellationToken);

        return new ReturningResponse
        {
            LeftOn = exit?.LeftOn,
            PositionLevel = employee.PositionLevel,
            PossibleManagers = await _reportingLine.GetPossibleManagersAsync(employee.CompanyId, employee.DepartmentId, employee.PositionLevel, cancellationToken),
            WaitingEmployees = waiting.Select(ReportMoves.ToMoved).ToList()
        };
    }

    // Step 2: do it. All of it or nothing.
    public async Task<EmployeeStatusResponse> Handle(ActivateEmployeeCommand request, CancellationToken cancellationToken)
    {
        var departmentId = (await _unitOfWork.Employees.GetAsync(request.EmployeeId, cancellationToken)
            ?? throw new NotFoundException("This employee does not exist.")).DepartmentId;

        List<Employee> moved = [];
        await _unitOfWork.ExecuteInTransactionAsync(async () =>
        {
            await _unitOfWork.Departments.LockAsync(departmentId, cancellationToken);
            var employee = await FindAsync(request.EmployeeId, cancellationToken);
            var jobTitle = await CheckCanReturnAsync(employee, cancellationToken);

            // 1. The dates.
            var exit = await _unitOfWork.Employees.FindOpenExitAsync(employee.EmployeeId, cancellationToken);
            if (exit is not null)
            {
                if (request.ReturnedOn < exit.LeftOn)
                    throw new BusinessException($"The day of coming back can't be before the last working day: {exit.LeftOn:yyyy-MM-dd}.");
                exit.ReturnedOn = request.ReturnedOn;
            }

            // 2. The person. HR chooses the manager again, because the old one may have left too.
            var manager = (await _reportingLine.ChooseAsync(employee.CompanyId, employee.DepartmentId, employee.PositionLevel, request.ManagerEmployeeId, cancellationToken))!;
            ReportMoves.SetManager(employee, manager);
            employee.IsActive = true;

            // 3. The people who were waiting for somebody in this position.
            moved = await GetWaitingAsync(employee, cancellationToken);
            foreach (var person in moved)
                ReportMoves.SetManager(person, new PossibleManagerResponse { EmployeeId = employee.EmployeeId, PositionLevel = employee.PositionLevel });
            await _unitOfWork.SaveChangesAsync(cancellationToken);

            await _departmentLeads.UpdateAsync(departmentId, cancellationToken);

            // 4. The login stays disabled. The system admin hears about it, and opens it.
            await _notifier.EmployeeReturnedAsync(employee, jobTitle.NameEn, manager, moved, cancellationToken);
        }, cancellationToken);

        _logger.LogInformation("Employee {EmployeeId} was activated by login {UserId}.", request.EmployeeId, _currentUser.UserId);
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

    private async Task<JobTitle> CheckCanReturnAsync(Employee employee, CancellationToken cancellationToken)
    {
        if (employee.IsActive)
            throw new BusinessException("This employee is active already.");
        if (employee.PositionLevel == PositionLevel.Owner)
            throw new BusinessException("The owner of a company can't be changed here.");

        var department = await _unitOfWork.Departments.GetAsync(employee.DepartmentId, cancellationToken);
        if (department is null || !department.IsActive)
            throw new BusinessException("The department of this employee is not active. Activate it first.");

        var jobTitle = await _unitOfWork.JobTitles.FindAsync(employee.JobTitleId, cancellationToken);
        if (jobTitle is null || !jobTitle.IsActive)
            throw new BusinessException("The job title of this employee is not active. Activate it first.");

        // Yasser left and Sara is the manager now. He can't come back as a second manager.
        if (employee.PositionLevel == PositionLevel.Manager)
            await _departmentLeads.CheckManagerPlaceIsFreeAsync(employee.DepartmentId, cancellationToken);
        return jobTitle;
    }

    private async Task<List<Employee>> GetWaitingAsync(Employee employee, CancellationToken cancellationToken)
    {
        return await _unitOfWork.Employees.FindWaitingForAsync(employee.DepartmentId, employee.PositionLevel, cancellationToken);
    }
    #endregion
}
