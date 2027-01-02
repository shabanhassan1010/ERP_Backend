#region
using System.Text.Json;
using ErpSystem.Application.Features.Employees.DTOs;
using ErpSystem.Application.Features.Me;
using ErpSystem.Application.Interfaces;
using ErpSystem.Domain.Enums;
using ErpSystem.Domain.Models.Collaboration;
using ErpSystem.Domain.Models.Organisation;
using ErpSystem.Domain.Models.Teams;
using ErpSystem.Domain.Models.WorkDomains;
#endregion

namespace ErpSystem.Application.Features.Notifications;

// Writes the messages of the bell. Call it inside the transaction of the change: if the change fails, its messages go away with it.
public class Notifier
{
    #region Constructor
    private readonly IUnitOfWork _unitOfWork;
    private readonly ICurrentUser _currentUser;
    private readonly TimeProvider _timeProvider;

    public Notifier(IUnitOfWork unitOfWork, ICurrentUser currentUser, TimeProvider timeProvider)
    {
        _unitOfWork = unitOfWork;
        _currentUser = currentUser;
        _timeProvider = timeProvider;
    }
    #endregion

    // Heba recorded Sara: her department hears that she came, and the admins hear that she needs a login.
    public async Task EmployeeAddedAsync(Employee employee, string departmentName, string jobTitleName, CancellationToken cancellationToken)
    {
        var who = $"{employee.NameEn} ({employee.EmployeeCode}), {jobTitleName}";

        // No page: a manager can't open the page People, so a click would only say "forbidden".
        var managers = await _unitOfWork.Users.GetDepartmentManagersAsync(employee.DepartmentId, employee.ManagerEmployeeId, cancellationToken);
        await SendAsync(NotificationTypes.NewEmployee, managers, $"New employee in {departmentName}", who, null, employee.EmployeeId, cancellationToken);

        // The record is the employee, so the screen can open the form "new login" with this person in it.
        var admins = await _unitOfWork.Users.GetIdsInRoleAsync(AppRole.SystemAdmin, cancellationToken);
        await SendAsync(NotificationTypes.NeedsLogin, admins, "New employee needs a login", $"{who}, {departmentName}", PageKeys.Users, employee.EmployeeId, cancellationToken);
    }

    // It waits in the bell until Sara signs in for the first time.
    public async Task LoginCreatedAsync(Guid userId, string employeeName, CancellationToken cancellationToken)
    {
        await SendAsync(NotificationTypes.Welcome, [userId], $"Welcome, {employeeName}", "Your login is ready. Messages for you appear here.", PageKeys.Profile, null, cancellationToken);
    }

    // Adham became a supervisor. He hears it, his new manager hears it, and so does everybody who has another manager now.
    public async Task PositionChangedAsync(Employee employee, string jobTitleName, PossibleManagerResponse manager, bool managerIsNew,
                                           List<Employee> moved, CancellationToken cancellationToken)
    {
        // People without a login, or with a disabled one, are not in the list. They are skipped.
        var logins = await _unitOfWork.Users.GetIdsOfEmployeesAsync([employee.EmployeeId, manager.EmployeeId], cancellationToken);
        List<Guid> LoginOf(int employeeId) => logins.TryGetValue(employeeId, out var userId) ? [userId] : [];

        await SendAsync(NotificationTypes.PositionChanged, LoginOf(employee.EmployeeId), "Your job title has changed",
            $"You are now {jobTitleName}, and you report to {manager.NameEn}.", PageKeys.Profile, null, cancellationToken);

        if (managerIsNew)
            await SendAsync(NotificationTypes.NewReport, LoginOf(manager.EmployeeId), "Somebody new reports to you",
                $"{employee.NameEn} ({employee.EmployeeCode}), {jobTitleName}", null, employee.EmployeeId, cancellationToken);

        await ManagerChangedAsync(moved, cancellationToken);
    }

    // Adham moved from HR to IT. He hears it, his new manager hears it, and so does everybody who has another manager now.
    public async Task TransferredAsync(Employee employee, string departmentName, string jobTitleName, PossibleManagerResponse manager,
                                       List<Employee> moved, CancellationToken cancellationToken)
    {
        var logins = await _unitOfWork.Users.GetIdsOfEmployeesAsync([employee.EmployeeId, manager.EmployeeId], cancellationToken);
        List<Guid> LoginOf(int employeeId) => logins.TryGetValue(employeeId, out var userId) ? [userId] : [];

        await SendAsync(NotificationTypes.Transferred, LoginOf(employee.EmployeeId), "You work in another department now",
            $"{departmentName}, {jobTitleName}. Your new code is {employee.EmployeeCode}, and you report to {manager.NameEn}.", PageKeys.Profile, null, cancellationToken);
        await SendAsync(NotificationTypes.NewReport, LoginOf(manager.EmployeeId), "Somebody new reports to you",
            $"{employee.NameEn} ({employee.EmployeeCode}), {jobTitleName}", null, employee.EmployeeId, cancellationToken);
        await ManagerChangedAsync(moved, cancellationToken);
    }

    // Yasser is the owner of Ak-Group now. He hears it, and so does everybody who has another manager now. The login of the old owner is closed.
    public async Task OwnerChangedAsync(Employee owner, string companyName, List<Employee> moved, CancellationToken cancellationToken)
    {
        var logins = await _unitOfWork.Users.GetIdsOfEmployeesAsync([owner.EmployeeId], cancellationToken);
        await SendAsync(NotificationTypes.CompanyOwner, logins.Values.ToList(), $"You are the owner of {companyName} now",
            $"Your code is {owner.EmployeeCode}. The dashboard shows the whole company.", PageKeys.Dashboard, null, cancellationToken);
        await ManagerChangedAsync(moved, cancellationToken);
    }

    // Everybody in the list reports to somebody else now. Call it after the save.
    public async Task ManagerChangedAsync(List<Employee> moved, CancellationToken cancellationToken)
    {
        var logins = await _unitOfWork.Users.GetIdsOfEmployeesAsync(moved.Select(e => e.EmployeeId).ToList(), cancellationToken);
        foreach (var person in moved.Where(p => logins.ContainsKey(p.EmployeeId)))
        {
            var newManager = (await _unitOfWork.Employees.GetAsync(person.EmployeeId, cancellationToken))!.ManagerName;
            await SendAsync(NotificationTypes.ManagerChanged, [logins[person.EmployeeId]], "You have a new manager",
                $"You report to {newManager} now.", PageKeys.Profile, null, cancellationToken);
        }
    }

    // Adham is back. His manager hears it, and the admins hear that his login is still closed.
    public async Task EmployeeReturnedAsync(Employee employee, string jobTitleName, PossibleManagerResponse manager, List<Employee> moved, CancellationToken cancellationToken)
    {
        var who = $"{employee.NameEn} ({employee.EmployeeCode}), {jobTitleName}";

        var managerLogin = await _unitOfWork.Users.GetIdsOfEmployeesAsync([manager.EmployeeId], cancellationToken);
        await SendAsync(NotificationTypes.NewReport, managerLogin.Values.ToList(), "Somebody new reports to you", who, null, employee.EmployeeId, cancellationToken);
        await ManagerChangedAsync(moved, cancellationToken);

        var admins = await _unitOfWork.Users.GetIdsInRoleAsync(AppRole.SystemAdmin, cancellationToken);
        if (employee.UserId is null)
            await SendAsync(NotificationTypes.NeedsLogin, admins, "An employee came back and needs a login", who, PageKeys.Users, employee.EmployeeId, cancellationToken);
        else
            await SendAsync(NotificationTypes.LoginStillDisabled, admins, "An employee came back", $"{who}. The login is still disabled.", PageKeys.Users, employee.EmployeeId, cancellationToken);
    }

    #region Teams
    // A click opens the team, because a member may look at it.
    public async Task TeamMembersAddedAsync(Team team, List<int> employeeIds, CancellationToken cancellationToken)
    {
        var logins = await _unitOfWork.Users.GetIdsOfEmployeesAsync(employeeIds, cancellationToken);
        await SendAsync(NotificationTypes.TeamMemberAdded, logins.Values.ToList(), "You joined a team", team.NameEn, PageKeys.Teams, team.TeamId, cancellationToken);
    }

    // No page: the team is not theirs any more, so a click would only say that it does not exist.
    public async Task TeamMemberRemovedAsync(Team team, int employeeId, CancellationToken cancellationToken)
    {
        var logins = await _unitOfWork.Users.GetIdsOfEmployeesAsync([employeeId], cancellationToken);
        await SendAsync(NotificationTypes.TeamMemberRemoved, logins.Values.ToList(), $"You are not in {team.NameEn} any more",
            "You still work in the same department.", null, team.TeamId, cancellationToken);
    }

    // Without the reason: it is for the manager and the supervisors of the department, on the page of the team.
    public async Task TeamDeactivatedAsync(Team team, List<int> employeeIds, CancellationToken cancellationToken)
    {
        var logins = await _unitOfWork.Users.GetIdsOfEmployeesAsync(employeeIds, cancellationToken);
        await SendAsync(NotificationTypes.TeamDeactivated, logins.Values.ToList(), $"The team {team.NameEn} was closed",
            "You are not in it any more. You still work in the same department.", null, team.TeamId, cancellationToken);
    }

    public async Task KeyPersonChangedAsync(Team team, int newEmployeeId, int? oldEmployeeId, CancellationToken cancellationToken)
    {
        var logins = await _unitOfWork.Users.GetIdsOfEmployeesAsync(oldEmployeeId is null ? [newEmployeeId] : [newEmployeeId, oldEmployeeId.Value], cancellationToken);
        foreach (var (employeeId, userId) in logins)
        {
            var title = employeeId == newEmployeeId ? $"You are the Key Person of {team.NameEn}" : $"You are not the Key Person of {team.NameEn} any more";
            var body = employeeId == newEmployeeId ? "You get the tickets of the team and give them out." : "You stay in the team as a member.";
            await SendAsync(NotificationTypes.KeyPersonChanged, [userId], title, body, PageKeys.Teams, team.TeamId, cancellationToken);
        }
    }

    public async Task KeyPersonMissingAsync(Team team, string whoLeft, CancellationToken cancellationToken)
    {
        var leads = await _unitOfWork.Users.GetIdsOfDepartmentLeadsAsync(team.DepartmentId, cancellationToken);
        await SendAsync(NotificationTypes.KeyPersonMissing, leads, $"{team.NameEn} has no Key Person",
            $"{whoLeft} is not in the team any more. Choose another Key Person.", PageKeys.Teams, team.TeamId, cancellationToken);
    }
    #endregion

    #region Setup admin, triage and viewer
    public async Task ServiceRoleGivenAsync(int workDomainId, string domainName, int employeeId, WorkDomainRole role, CancellationToken cancellationToken)
    {
        var logins = await _unitOfWork.Users.GetIdsOfEmployeesAsync([employeeId], cancellationToken);
        var body = role switch
        {
            WorkDomainRole.Admin => "You set up its statuses, priorities and categories.",
            WorkDomainRole.Triage => "You send the tickets without a team to the right team.",
            _ => "You can read its tickets and reports."
        };

        // Only the setup admin has the page for now. For the others a click would only say "forbidden".
        await SendAsync(NotificationTypes.ServiceRoleGiven, logins.Values.ToList(), $"You are {NameOf(role)} of {domainName}", body,
            role == WorkDomainRole.Admin ? PageKeys.WorkDomains : null, workDomainId, cancellationToken);
    }

    public async Task ServiceRoleEndedAsync(int workDomainId, string domainName, int employeeId, WorkDomainRole role, CancellationToken cancellationToken)
    {
        var logins = await _unitOfWork.Users.GetIdsOfEmployeesAsync([employeeId], cancellationToken);
        await SendAsync(NotificationTypes.ServiceRoleEnded, logins.Values.ToList(), $"You are not {NameOf(role)} of {domainName} any more",
            "Your work in the department stays the same.", null, workDomainId, cancellationToken);
    }

    // The manager names another one. Without a manager the system admin does it.
    public async Task SetupAdminMissingAsync(WorkDomain domain, string whoLeft, CancellationToken cancellationToken)
    {
        var managers = await _unitOfWork.Departments.FindCurrentRolesAsync(domain.OwnerDepartmentId, PositionLevel.Manager, cancellationToken);
        var people = (await _unitOfWork.Users.GetIdsOfEmployeesAsync(managers.Select(m => m.EmployeeId).ToList(), cancellationToken)).Values.ToList();
        if (people.Count == 0)
            people = await _unitOfWork.Users.GetIdsInRoleAsync(AppRole.SystemAdmin, cancellationToken);

        await SendAsync(NotificationTypes.SetupAdminMissing, people, $"{domain.NameEn} has no setup admin",
            $"{whoLeft} does not work in the department any more. Name another one.", PageKeys.WorkDomains, domain.WorkDomainId, cancellationToken);
    }

    private static string NameOf(WorkDomainRole role) => role switch
    {
        WorkDomainRole.Admin => "the setup admin",
        WorkDomainRole.Triage => "triage",
        _ => "a viewer"
    };
    #endregion

    #region Private Methods
    private async Task SendAsync(string type, List<Guid> userIds, string title, string body, string? pageKey, long? recordId, CancellationToken cancellationToken)
    {
        // Who did it knows it already. Distinct = one message for each person.
        var people = userIds.Where(id => id != _currentUser.UserId).Distinct().ToList();
        if (people.Count == 0)
            return;

        var now = _timeProvider.GetUtcNow().UtcDateTime;
        _unitOfWork.Notifications.Add(new OutboxMessage
        {
            MessageType = type,
            PayloadJson = JsonSerializer.Serialize(new { userIds = people, recordId }),
            ProcessedAt = now,   // nothing is left to send. When email comes, its messages stay null here until a worker sends them
            Notifications = people.Select(userId => new UserNotification
            {
                UserId = userId,
                Title = title,
                Body = body,
                PageKey = pageKey,
                RecordId = recordId
            }).ToList()
        });
        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }
    #endregion
}
