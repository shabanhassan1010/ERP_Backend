using ErpSystem.Application.Interfaces;
using ErpSystem.Domain.Exceptions;
using ErpSystem.Domain.Models.Organisation;

namespace ErpSystem.Application.Features.Employees;

// Before a change of one employee: locks their department, then reads them. So two changes in one department come one after the other.
public class EmployeeLocker
{
    private readonly IUnitOfWork _unitOfWork;

    public EmployeeLocker(IUnitOfWork unitOfWork)
    {
        _unitOfWork = unitOfWork;
    }

    // Call it inside a transaction. otherDepartmentId = where the person goes, for a transfer.
    public async Task<Employee> FindAndLockAsync(int employeeId, CancellationToken cancellationToken, int? otherDepartmentId = null)
    {
        // Not FindAsync: EF Core would remember this first answer, and give it again after the lock.
        var departmentId = (await _unitOfWork.Employees.GetAsync(employeeId, cancellationToken)
            ?? throw new NotFoundException("This employee does not exist.")).DepartmentId;

        // Always the smaller id first. Otherwise a transfer from HR to IT and one from IT to HR could wait for each other forever.
        int[] departmentIds = [departmentId, otherDepartmentId ?? departmentId];
        foreach (var id in departmentIds.Distinct().Order())
            await _unitOfWork.Departments.LockAsync(id, cancellationToken);

        var employee = (await _unitOfWork.Employees.FindAsync(employeeId, cancellationToken))!;
        if (employee.DepartmentId != departmentId)
            throw new ConflictException("This employee has just moved to another department. Open the form again.");
        return employee;
    }
}
