#region
using System.Text.Json;
using ErpSystem.Application.Features.Notifications;
using ErpSystem.Application.Interfaces;
using ErpSystem.Domain.Enums;
using ErpSystem.Domain.Models.Organisation;
using ErpSystem.Domain.Models.Teams;
#endregion

namespace ErpSystem.Application.Features.Teams;

// Somebody was moved to another department, left the company, or became a manager or the owner. They are not in any team of the department any more.
// A team that loses its Key Person stays active, and those who lead the department hear that they must choose another one.
public class TeamLeaver
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly Notifier _notifier;
    private readonly ICurrentUser _currentUser;
    private readonly TimeProvider _timeProvider;

    public TeamLeaver(IUnitOfWork unitOfWork, Notifier notifier, ICurrentUser currentUser, TimeProvider timeProvider)
    {
        _unitOfWork = unitOfWork;
        _notifier = notifier;
        _currentUser = currentUser;
        _timeProvider = timeProvider;
    }

    // Call it inside the transaction, after the department is locked and the person is saved. So the person is not told about their own old team.
    public async Task LeaveAllAsync(Employee employee, MembershipEndReason reason, CancellationToken cancellationToken)
    {
        var memberships = await _unitOfWork.Teams.FindCurrentMembershipsAsync(employee.EmployeeId, cancellationToken);
        if (memberships.Count == 0)
            return;

        var now = _timeProvider.GetUtcNow().UtcDateTime;
        foreach (var membership in memberships)
        {
            membership.End(now, _currentUser.EmployeeId, reason);
            if (membership.Role == TeamRoleCode.KeyPerson)
                membership.Team.Events.Add(new TeamEvent
                {
                    EventType = TeamEventTypes.KeyPersonMissing,
                    ActorEmployeeId = _currentUser.EmployeeId,
                    OccurredAt = now,
                    DataJson = JsonSerializer.Serialize(new { fromEmployeeId = employee.EmployeeId })
                });
        }
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        foreach (var team in memberships.Where(m => m.Role == TeamRoleCode.KeyPerson).Select(m => m.Team))
            await _notifier.KeyPersonMissingAsync(team, employee.NameEn, cancellationToken);
    }
}
