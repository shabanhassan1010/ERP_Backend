#region
using ErpSystem.Application.Common;
using ErpSystem.Application.Features.Departments.DTOs;
using ErpSystem.Application.Features.Employees.DTOs;
using ErpSystem.Application.Features.Notifications;
using ErpSystem.Application.Interfaces;
using ErpSystem.Domain.Enums;
using ErpSystem.Domain.Exceptions;
using ErpSystem.Domain.Models.Organisation;
using MediatR;
#endregion

namespace ErpSystem.Application.Features.Employees.Commands;

public class CreateEmployeeCommandHandler : IRequestHandler<CreateEmployeeCommand, CreateEmployeeResponse>
{
    #region Constructor
    private readonly IUnitOfWork _unitOfWork;
    private readonly ReportingLine _reportingLine;
    private readonly Notifier _notifier;
    private readonly DepartmentLeads _departmentLeads;

    public CreateEmployeeCommandHandler(IUnitOfWork unitOfWork, ReportingLine reportingLine, Notifier notifier, DepartmentLeads departmentLeads)
    {
        _unitOfWork = unitOfWork;
        _reportingLine = reportingLine;
        _notifier = notifier;
        _departmentLeads = departmentLeads;
    }
    #endregion

    public async Task<CreateEmployeeResponse> Handle(CreateEmployeeCommand request, CancellationToken cancellationToken)
    {
        // 1. The department and the job title must be active.
        var department = await _unitOfWork.Departments.GetAsync(request.DepartmentId, cancellationToken);
        if (department is null || !department.IsActive)
            throw new BusinessException("The department does not exist or is not active.");

        var jobTitle = await _unitOfWork.JobTitles.FindAsync(request.JobTitleId, cancellationToken);
        if (jobTitle is null || !jobTitle.IsActive)
            throw new BusinessException("The job title does not exist or is not active.");

        var level = jobTitle.PositionLevel;
        if (level == PositionLevel.Owner && await _unitOfWork.Employees.GetActiveOwnerAsync(department.CompanyId, cancellationToken) is not null)
            throw new ConflictException("This company already has an owner.");

        // 2. All the changes together or nothing: the number, the employee, the role, the people who move, and the messages.
        var employee = new Employee();
        List<Employee> moved = [];
        await _unitOfWork.ExecuteInTransactionAsync(async () =>
        {
            // The code comes first, because taking the number also locks the department. So who can be the manager can't change under us.
            employee.EmployeeCode = await MakeCodeAsync(department, cancellationToken);
            if (level == PositionLevel.Manager)
                await _departmentLeads.CheckManagerPlaceIsFreeAsync(department.DepartmentId, cancellationToken);

            var manager = await _reportingLine.ChooseAsync(department.CompanyId, department.DepartmentId, level, request.ManagerEmployeeId, cancellationToken);

            employee.CompanyId = department.CompanyId;
            employee.DepartmentId = department.DepartmentId;
            employee.JobTitleId = jobTitle.JobTitleId;
            employee.PositionLevel = level;
            employee.ManagerEmployeeId = manager?.EmployeeId;
            employee.ManagerLevel = manager?.PositionLevel;
            employee.NameEn = request.NameEn.Trim();
            employee.NameAr = request.NameAr.TrimToNull();
            employee.Email = request.Email.TrimToNull();
            employee.HireDate = request.HireDate;
            _unitOfWork.Employees.Add(employee);

            if (level is PositionLevel.Manager or PositionLevel.Supervisor)
                moved = await MoveWaitingPeopleAsync(employee, cancellationToken);

            await _unitOfWork.SaveChangesAsync(cancellationToken);

            // After the save, because both need the id of the employee.
            await _departmentLeads.UpdateAsync(department.DepartmentId, cancellationToken);
            await _notifier.EmployeeAddedAsync(employee, department.NameEn, jobTitle.NameEn, cancellationToken);
        }, cancellationToken);

        return new CreateEmployeeResponse
        {
            Employee = (await _unitOfWork.Employees.GetAsync(employee.EmployeeId, cancellationToken))!,
            MovedEmployees = moved.Select(e => new MovedEmployeeResponse { EmployeeId = e.EmployeeId, EmployeeCode = e.EmployeeCode, NameEn = e.NameEn }).ToList()
        };
    }

    #region Private Methods
    // HO + IT + 1 = HO-IT-001. After 999 comes 1000.
    private async Task<string> MakeCodeAsync(DepartmentResponse department, CancellationToken cancellationToken)
    {
        var company = (await _unitOfWork.Companies.GetAsync(department.CompanyId, cancellationToken))!;

        while (true)
        {
            var number = await _unitOfWork.Departments.TakeNextEmployeeNumberAsync(department.DepartmentId, cancellationToken);
            var code = $"{company.Code}-{department.Code}-{number:D3}";

            // Almost always free. It is taken only when another department had the same code before, so we go on to the next number.
            if (!await _unitOfWork.Employees.CodeExistsAsync(code, cancellationToken))
                return code;
        }
    }

    // Example: Nada is under the owner, because IT had no supervisor. Now its supervisor comes, so Nada moves to them.
    private async Task<List<Employee>> MoveWaitingPeopleAsync(Employee newManager, CancellationToken cancellationToken)
    {
        var people = await _unitOfWork.Employees.FindWaitingForAsync(newManager.DepartmentId, newManager.PositionLevel, cancellationToken);
        foreach (var person in people)
        {
            person.Manager = newManager;   // the object, not the id: the new employee has no id before the save
            person.ManagerLevel = newManager.PositionLevel;
        }
        return people;
    }
    #endregion
}
