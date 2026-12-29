using ErpSystem.Application.Features.Employees.DTOs;
using ErpSystem.Application.Interfaces;
using ErpSystem.Domain.Exceptions;

namespace ErpSystem.Application.Features.Users;

// Ties a login to an employee: the column HR_EMPLOYEE.UserId. Used for a new login, and for a login that was made before its employee.
public class EmployeeLink
{
    private readonly IUnitOfWork _unitOfWork;

    public EmployeeLink(IUnitOfWork unitOfWork)
    {
        _unitOfWork = unitOfWork;
    }

    // A clear message for the usual mistakes. Gives the employee back when everything is fine.
    public async Task<EmployeeResponse> CheckEmployeeIsFreeAsync(int employeeId, CancellationToken cancellationToken)
    {
        var employee = await _unitOfWork.Employees.GetAsync(employeeId, cancellationToken);
        if (employee is null || !employee.IsActive)
            throw new BusinessException("The employee does not exist or is not active.");
        if (employee.HasLogin)
            throw new BusinessException("This employee already has a login.");
        return employee;
    }

    // The real lock. If another admin was faster, nothing is linked and the transaction takes everything back.
    public async Task LinkAsync(int employeeId, Guid userId, CancellationToken cancellationToken)
    {
        if (!await _unitOfWork.Employees.TryLinkLoginAsync(employeeId, userId, cancellationToken))
            throw new ConflictException("Somebody has just made a login for this employee. Check the list.");
    }
}
