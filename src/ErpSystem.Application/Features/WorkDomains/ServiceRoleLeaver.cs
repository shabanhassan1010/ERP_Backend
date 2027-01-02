#region
using ErpSystem.Application.Features.Notifications;
using ErpSystem.Application.Interfaces;
using ErpSystem.Domain.Enums;
using ErpSystem.Domain.Models.Organisation;
#endregion

namespace ErpSystem.Application.Features.WorkDomains;

// Setup admin, triage and viewer work in the department itself. So somebody who moves to another department, or leaves the company, loses these roles.
public class ServiceRoleLeaver
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly Notifier _notifier;
    private readonly TimeProvider _timeProvider;

    public ServiceRoleLeaver(IUnitOfWork unitOfWork, Notifier notifier, TimeProvider timeProvider)
    {
        _unitOfWork = unitOfWork;
        _notifier = notifier;
        _timeProvider = timeProvider;
    }

    // Call it inside the transaction, after the person is saved and the leads of the department are up to date.
    public async Task EndRolesOutsideTheDepartmentAsync(Employee employee, CancellationToken cancellationToken)
    {
        var roles = (await _unitOfWork.WorkDomains.FindCurrentRolesAsync(employee.EmployeeId, cancellationToken))
            .Where(r => !employee.IsActive || r.WorkDomain.OwnerDepartmentId != employee.DepartmentId)
            .ToList();
        if (roles.Count == 0)
            return;

        foreach (var role in roles)
            role.ValidTo = _timeProvider.GetUtcNow().UtcDateTime;
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        foreach (var domain in roles.Where(r => r.Role == WorkDomainRole.Admin).Select(r => r.WorkDomain))
            if (!(await _unitOfWork.WorkDomains.GetSetupAsync(domain.WorkDomainId, cancellationToken)).HasSetupAdmin)
                await _notifier.SetupAdminMissingAsync(domain, employee.NameEn, cancellationToken);
    }
}
