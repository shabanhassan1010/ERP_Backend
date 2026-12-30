#region
using ErpSystem.Application.Interfaces;
using ErpSystem.Domain.Enums;
using ErpSystem.Domain.Exceptions;
using ErpSystem.Domain.Models.Organisation;
#endregion

namespace ErpSystem.Application.Features.Employees;

// Keeps HR_DEPARTMENT_ROLE right: who is the manager and the supervisor of a department today, and who was it before.
// Call UpdateAsync after every change of the people of a department, inside the same transaction.
public class DepartmentLeads
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly TimeProvider _timeProvider;

    public DepartmentLeads(IUnitOfWork unitOfWork, TimeProvider timeProvider)
    {
        _unitOfWork = unitOfWork;
        _timeProvider = timeProvider;
    }

    // One manager for each department. Call it for everything that makes somebody a manager: a new employee, a promotion, and later a transfer or a return.
    // When you save, call it after the department is locked, so two people can't take the place at the same moment.
    public async Task CheckManagerPlaceIsFreeAsync(int departmentId, CancellationToken cancellationToken)
    {
        var managers = await _unitOfWork.Employees.GetActiveInDepartmentAsync(departmentId, PositionLevel.Manager, cancellationToken);
        if (managers.Count > 0)
            throw new BusinessException($"The department still has a manager: {managers[0].NameEn}. The place must be free first.");
    }

    public async Task UpdateAsync(int departmentId, CancellationToken cancellationToken)
    {
        await UpdateAsync(departmentId, PositionLevel.Manager, cancellationToken);
        await UpdateAsync(departmentId, PositionLevel.Supervisor, cancellationToken);
    }

    #region Private Methods
    private async Task UpdateAsync(int departmentId, PositionLevel level, CancellationToken cancellationToken)
    {
        var now = _timeProvider.GetUtcNow().UtcDateTime;
        var current = await _unitOfWork.Departments.FindCurrentRolesAsync(departmentId, level, cancellationToken);

        // 1. Who left, or has another position now, does not lead the department any more. The row stays, with an end date.
        var ended = current.Where(r => !r.Employee.IsActive || r.Employee.PositionLevel != level || r.Employee.DepartmentId != departmentId).ToList();
        foreach (var role in ended)
            role.ValidTo = now;

        // Saved before the next step, because the database accepts one current manager only.
        if (ended.Count > 0)
            await _unitOfWork.SaveChangesAsync(cancellationToken);
        if (ended.Count < current.Count)
            return;   // somebody still has the role

        // 2. Nobody has it: the first active person in this position gets it.
        var next = await _unitOfWork.Employees.GetFirstActiveIdAsync(departmentId, level, cancellationToken);
        if (next is null)
            return;

        _unitOfWork.Departments.AddRole(new DepartmentRole
        {
            DepartmentId = departmentId,
            EmployeeId = next.Value,
            IsManager = level == PositionLevel.Manager,
            IsSupervisor = level == PositionLevel.Supervisor,
            ValidFrom = now
        });
        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }
    #endregion
}
