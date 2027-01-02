#region
using System.Net;
using System.Net.Http.Json;
using ErpSystem.Application.Features.Me;
using ErpSystem.Application.Features.Me.DTOs;
using ErpSystem.Application.Features.Notifications;
using ErpSystem.Application.Features.Teams.DTOs;
using ErpSystem.Application.Features.WorkDomains.DTOs;
using ErpSystem.Domain.Enums;
using ErpSystem.Domain.Models.Organisation;
using ErpSystem.IntegrationTests.Organisation;
using ErpSystem.IntegrationTests.Setup;
using Microsoft.EntityFrameworkCore;
#endregion

namespace ErpSystem.IntegrationTests.WorkDomains;

// DM-01 and DM-02: the numbers are the cases in 06-Work-Domains.md.
[Collection(ApiCollection.Name)]
public class WorkDomainTests : DepartmentTestBase
{
    private const string DomainsUrl = "api/v1/work-domains";

    public WorkDomainTests(ErpSystemApi api) : base(api)
    {
    }

    #region DM-01: the department and its switches
    [Fact]   // 1, 2, 5
    public async Task Create_Should_AddAClosedDepartment_OnlyOnce()
    {
        var place = await NewPlaceAsync();
        var shaban = await SignInAsAdminAsync();
        var code = NewCode();

        var domain = await ReadDataAsync<WorkDomainDetailsResponse>(await CreateAsync(shaban, place.DepartmentId, code.ToLower()), HttpStatusCode.Created);

        Assert.Equal(code, domain.Code);
        Assert.False(domain.IsActive);
        Assert.True(domain is { TicketsEnabled: true, EvaluationEnabled: true, TasksEnabled: false, CanEdit: true, CanEditStaff: true });
        Assert.Equal(["PEOPLE", "SETUP_ADMIN", "STATUSES", "PRIORITIES", "CATEGORIES"], domain.Checklist.Select(c => c.Key));
        Assert.All(domain.Checklist, item => Assert.False(item.IsDone));
        await ReadErrorAsync(await CreateAsync(shaban, place.DepartmentId, NewCode()), HttpStatusCode.Conflict);

        // Another name and other switches. The code stays, also when somebody sends one.
        var saved = await ReadDataAsync<WorkDomainDetailsResponse>(await shaban.PutAsJsonAsync($"{DomainsUrl}/{domain.WorkDomainId}",
            new { nameEn = " IT service ", tasksEnabled = true, allowSelfClaim = true, requireReassignReason = true, code = "OTHER" }));
        Assert.Equal(("IT service", code), (saved.NameEn, saved.Code));
        Assert.True(saved is { TicketsEnabled: false, TasksEnabled: true, AllowSelfClaim: true, RequireReassignReason: true, EvaluationEnabled: false });
        Assert.DoesNotContain(saved.Checklist, item => item.Key == "CATEGORIES");   // no tickets, so no categories
        Assert.Contains(await ReadDataAsync<List<WorkDomainResponse>>(await shaban.GetAsync(DomainsUrl)), d => d.WorkDomainId == domain.WorkDomainId);
    }

    [Fact]   // 1, 3
    public async Task Create_Should_TakeTheCodeOfTheDepartment_AndAskForAnotherWhenItIsTaken()
    {
        var (first, second, longCode) = (await NewPlaceAsync(), await NewPlaceAsync(), await NewPlaceAsync());
        var shaban = await SignInAsAdminAsync();
        var code = NewCode();
        await SetDepartmentAsync(first, code);
        await SetDepartmentAsync(second, code);
        await SetDepartmentAsync(longCode, "PEOPLE-AND-CULTURE");

        Assert.Equal(code, (await ReadDataAsync<WorkDomainDetailsResponse>(await CreateAsync(shaban, first.DepartmentId, null), HttpStatusCode.Created)).Code);
        Assert.Contains(code, (await ReadErrorAsync(await CreateAsync(shaban, second.DepartmentId, null), HttpStatusCode.Conflict)).Message);
        await ReadErrorAsync(await CreateAsync(shaban, longCode.DepartmentId, null), HttpStatusCode.UnprocessableEntity);
        await ReadErrorAsync(await CreateAsync(shaban, second.DepartmentId, "IT-2"), HttpStatusCode.BadRequest);
        await ReadDataAsync<WorkDomainDetailsResponse>(await CreateAsync(shaban, second.DepartmentId, NewCode()), HttpStatusCode.Created);
    }

    [Fact]   // 4
    public async Task Create_Should_Refuse_AClosedDepartment_OrAServiceWithNothingInIt()
    {
        var place = await NewPlaceAsync();
        var shaban = await SignInAsAdminAsync();

        await ReadErrorAsync(await shaban.PostAsJsonAsync(DomainsUrl, new { departmentId = place.DepartmentId, code = NewCode(), nameEn = "IT" }), HttpStatusCode.BadRequest);
        await ReadErrorAsync(await CreateAsync(shaban, int.MaxValue, NewCode()), HttpStatusCode.UnprocessableEntity);
        await SetDepartmentAsync(place, "HR", isActive: false);
        await ReadErrorAsync(await CreateAsync(shaban, place.DepartmentId, NewCode()), HttpStatusCode.UnprocessableEntity);
    }

    [Fact]   // 1, 16
    public async Task Checklist_Should_FollowThePeopleOfTheDepartment()
    {
        var place = await NewPlaceAsync();
        var shaban = await SignInAsAdminAsync();
        var domainId = await NewDomainAsync(shaban, place);
        var manager = await AddAsync(place, PositionLevel.Manager, "Heba");
        var mohamed = await AddAsync(place, PositionLevel.Employee, "mohamed", manager);
        Assert.False(await IsDoneAsync(shaban, domainId, "PEOPLE"));   // an employee without a team gets no tickets

        var managerDevice = await SignInAsEmployeeAsync(manager);
        var team = await ReadDataAsync<TeamDetailsResponse>(await managerDevice.PostAsJsonAsync("api/v1/teams", new { nameEn = "Support" }), HttpStatusCode.Created);
        await MustWorkAsync(await managerDevice.PostAsJsonAsync($"api/v1/teams/{team.TeamId}/members", new { employeeIds = new[] { mohamed.EmployeeId } }));
        await SetTeamActiveAsync(team.TeamId, true);
        Assert.True(await IsDoneAsync(shaban, domainId, "PEOPLE"));

        await SetTeamActiveAsync(team.TeamId, false);
        Assert.False(await IsDoneAsync(shaban, domainId, "PEOPLE"));

        await AddAsync(place, PositionLevel.Supervisor, "Ahmed Aboshady", manager);
        Assert.True(await IsDoneAsync(shaban, domainId, "PEOPLE"));
    }

    [Fact]   // 15
    public async Task DeactivateDepartment_Should_BeRefused_OnlyWhenTheServiceIsOpen()
    {
        var place = await NewPlaceAsync();
        var domainId = await NewDomainAsync(await SignInAsAdminAsync(), place);
        await LeaveAsync(place.Nabil);
        await SetOpenAsync(domainId, true);
        await ReadErrorAsync(await place.Heba.PostAsync($"api/v1/departments/{place.DepartmentId}/deactivate", null), HttpStatusCode.UnprocessableEntity);

        await SetOpenAsync(domainId, false);
        Assert.Equal(HttpStatusCode.OK, (await place.Heba.PostAsync($"api/v1/departments/{place.DepartmentId}/deactivate", null)).StatusCode);
    }
    #endregion

    #region DM-02: setup admin, triage and viewer
    [Fact]   // 6, 7, 8, 9, 13
    public async Task Manager_Should_NameThePeople_OfTheirOwnDepartment()
    {
        var place = await NewPlaceAsync();
        var domainId = await NewDomainAsync(await SignInAsAdminAsync(), place);
        var manager = await AddAsync(place, PositionLevel.Manager, "Heba");
        var ahmed = await AddAsync(place, PositionLevel.Supervisor, "Ahmed Aboshady", manager);
        var mohamed = await AddAsync(place, PositionLevel.Employee, "mohamed", ahmed);
        var (managerDevice, ahmedDevice, mohamedDevice) = (await SignInAsEmployeeAsync(manager), await SignInAsEmployeeAsync(ahmed), await SignInAsEmployeeAsync(mohamed));

        // The manager sees only their own department, and can't change its switches.
        Assert.Contains(PageKeys.WorkDomains, await PagesAsync(managerDevice));
        Assert.Equal(domainId, Assert.Single(await ReadDataAsync<List<WorkDomainResponse>>(await managerDevice.GetAsync(DomainsUrl))).WorkDomainId);
        Assert.True(await GetAsync(managerDevice, domainId) is { CanEdit: false, CanEditStaff: true });
        await ReadErrorAsync(await managerDevice.PutAsJsonAsync($"{DomainsUrl}/{domainId}", new { nameEn = "IT", ticketsEnabled = true }), HttpStatusCode.Forbidden);

        // The supervisor becomes the setup admin: the bell, the page, and the checklist.
        Assert.DoesNotContain(PageKeys.WorkDomains, await PagesAsync(ahmedDevice));
        await ReadDataAsync<WorkDomainDetailsResponse>(await NameAsync(managerDevice, domainId, ahmed.EmployeeId, WorkDomainRole.Admin));
        await ReadErrorAsync(await NameAsync(managerDevice, domainId, ahmed.EmployeeId, WorkDomainRole.Admin), HttpStatusCode.Conflict);
        Assert.Equal((PageKeys.WorkDomains, (long?)domainId), (await BellAsync(ahmedDevice)).Where(n => n.Type == NotificationTypes.ServiceRoleGiven).Select(n => (n.PageKey, n.RecordId)).Single());
        Assert.Contains(PageKeys.WorkDomains, await PagesAsync(ahmedDevice));
        Assert.True(await IsDoneAsync(ahmedDevice, domainId, "SETUP_ADMIN"));
        Assert.True(await GetAsync(ahmedDevice, domainId) is { CanEdit: false, CanEditStaff: false });

        // One person can have two roles. Ending one keeps the other, and keeps the old row.
        await NameAsync(managerDevice, domainId, mohamed.EmployeeId, WorkDomainRole.Triage);
        var domain = await ReadDataAsync<WorkDomainDetailsResponse>(await NameAsync(managerDevice, domainId, mohamed.EmployeeId, WorkDomainRole.Viewer));
        Assert.Equal(["mohamed Triage", "Ahmed Aboshady Admin", "mohamed Viewer"], domain.Staff.Select(s => $"{s.NameEn} {s.Role}"));
        var endUrl = $"{DomainsUrl}/{domainId}/staff/{domain.Staff[0].WorkDomainStaffId}/end";
        domain = await ReadDataAsync<WorkDomainDetailsResponse>(await managerDevice.PostAsync(endUrl, null));
        Assert.Equal(["Ahmed Aboshady Admin", "mohamed Viewer"], domain.Staff.Select(s => $"{s.NameEn} {s.Role}"));
        await ReadErrorAsync(await managerDevice.PostAsync(endUrl, null), HttpStatusCode.Conflict);
        Assert.Equal(["Ahmed Aboshady Admin now", "mohamed Triage before", "mohamed Viewer now"], await HistoryAsync(domainId));
        Assert.Contains(await BellAsync(mohamedDevice), n => n.Type == NotificationTypes.ServiceRoleEnded);
        Assert.DoesNotContain(PageKeys.WorkDomains, await PagesAsync(mohamedDevice));   // a viewer has nothing to read yet

        // The same role again later is a new row.
        await ReadDataAsync<WorkDomainDetailsResponse>(await NameAsync(managerDevice, domainId, mohamed.EmployeeId, WorkDomainRole.Triage));
    }

    [Fact]   // 10
    public async Task AddStaff_Should_TakeOnlyPeopleWhoWorkInTheDepartment()
    {
        var (place, other) = (await NewPlaceAsync(), await NewPlaceAsync());
        var shaban = await SignInAsAdminAsync();
        var domainId = await NewDomainAsync(shaban, place);
        var manager = await AddAsync(place, PositionLevel.Manager, "Heba");
        var left = await AddAsync(place, PositionLevel.Employee, "Somebody", manager);
        await LeaveAsync(left);

        foreach (var employeeId in new[] { other.Nabil.EmployeeId, left.EmployeeId, int.MaxValue })
            await ReadErrorAsync(await NameAsync(shaban, domainId, employeeId, WorkDomainRole.Triage), HttpStatusCode.UnprocessableEntity);
        await ReadErrorAsync(await shaban.PostAsJsonAsync($"{DomainsUrl}/{domainId}/staff", new { employeeId = manager.EmployeeId }), HttpStatusCode.BadRequest);

        Assert.Equal(["Heba", "Nabil"], (await ReadDataAsync<List<PossibleStaffResponse>>(await shaban.GetAsync($"{DomainsUrl}/{domainId}/possible-staff"))).Select(p => p.NameEn));
        await ReadDataAsync<WorkDomainDetailsResponse>(await NameAsync(shaban, domainId, manager.EmployeeId, WorkDomainRole.Admin));
    }

    [Fact]   // 11, 12
    public async Task OnlyTheManagerAndTheSystemAdmin_Should_NamePeople()
    {
        var (place, other) = (await NewPlaceAsync(), await NewPlaceAsync());
        var shaban = await SignInAsAdminAsync();
        var domainId = await NewDomainAsync(shaban, place);
        await NewDomainAsync(shaban, other);
        var manager = await AddAsync(place, PositionLevel.Manager, "Heba");
        var ahmed = await AddAsync(place, PositionLevel.Supervisor, "Ahmed Aboshady", manager);
        var mohamed = await AddAsync(place, PositionLevel.Employee, "mohamed", ahmed);
        var otherManager = await AddAsync(other, PositionLevel.Manager, "Manager of HR");

        // They can't see the page: an employee, a supervisor without the role, and the HR admin. The other manager sees only the other one.
        foreach (var device in new[] { await SignInAsEmployeeAsync(mohamed), await SignInAsEmployeeAsync(ahmed), place.Heba })
        {
            await ReadErrorAsync(await device.GetAsync(DomainsUrl), HttpStatusCode.Forbidden);
            await ReadErrorAsync(await NameAsync(device, domainId, mohamed.EmployeeId, WorkDomainRole.Viewer), HttpStatusCode.NotFound);
            await ReadErrorAsync(await CreateAsync(device, place.DepartmentId, NewCode()), HttpStatusCode.Forbidden);
        }
        var otherDevice = await SignInAsEmployeeAsync(otherManager);
        await ReadErrorAsync(await otherDevice.GetAsync($"{DomainsUrl}/{domainId}"), HttpStatusCode.NotFound);
        await ReadErrorAsync(await NameAsync(otherDevice, domainId, otherManager.EmployeeId, WorkDomainRole.Viewer), HttpStatusCode.NotFound);

        // The setup admin sees it, and can't name people.
        await NameAsync(shaban, domainId, ahmed.EmployeeId, WorkDomainRole.Admin);
        var ahmedDevice = await SignInAsEmployeeAsync(ahmed);
        await ReadErrorAsync(await NameAsync(ahmedDevice, domainId, mohamed.EmployeeId, WorkDomainRole.Viewer), HttpStatusCode.Forbidden);
        await ReadErrorAsync(await ahmedDevice.GetAsync($"{DomainsUrl}/{domainId}/possible-staff"), HttpStatusCode.Forbidden);
    }

    [Fact]   // 14
    public async Task MovingOrLeaving_Should_EndTheRoles_AndTellTheManagerWithoutASetupAdmin()
    {
        var place = await NewPlaceAsync();
        var shaban = await SignInAsAdminAsync();
        var domainId = await NewDomainAsync(shaban, place);
        var manager = await AddAsync(place, PositionLevel.Manager, "Heba");
        var mohamed = await AddAsync(place, PositionLevel.Employee, "mohamed", manager);
        var sara = await AddAsync(place, PositionLevel.Employee, "Sara", manager);
        foreach (var (person, role) in new[] { (mohamed, WorkDomainRole.Admin), (mohamed, WorkDomainRole.Viewer), (sara, WorkDomainRole.Admin) })
            await ReadDataAsync<WorkDomainDetailsResponse>(await NameAsync(shaban, domainId, person.EmployeeId, role));
        var managerDevice = await SignInAsEmployeeAsync(manager);

        // mohamed moves. Sara is still a setup admin, so the manager hears nothing.
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var newDepartmentId = await AddDepartmentAsync(place);
        await MustWorkAsync(await place.Heba.PostAsJsonAsync($"{Url}/{mohamed.EmployeeId}/transfer",
            new { departmentId = newDepartmentId, jobTitleId = place.Titles[PositionLevel.Employee], transferredOn = today }));
        Assert.Equal(["mohamed Admin before", "mohamed Viewer before", "Sara Admin now"], await HistoryAsync(domainId));
        Assert.DoesNotContain(await BellAsync(managerDevice), n => n.Type == NotificationTypes.SetupAdminMissing);

        // Sara leaves. Now there is none.
        await MustWorkAsync(await place.Heba.PostAsJsonAsync($"{Url}/{sara.EmployeeId}/deactivate", new { leftOn = today }));
        Assert.Equal("Sara Admin before", (await HistoryAsync(domainId)).Last());
        Assert.Equal((PageKeys.WorkDomains, (long?)domainId), (await BellAsync(managerDevice)).Where(n => n.Type == NotificationTypes.SetupAdminMissing).Select(n => (n.PageKey, n.RecordId)).Single());
        Assert.False(await IsDoneAsync(managerDevice, domainId, "SETUP_ADMIN"));
    }

    [Fact]   // 13
    public async Task EndStaff_Should_KeepTheLastSetupAdmin_OfAnOpenDepartment()
    {
        var place = await NewPlaceAsync();
        var shaban = await SignInAsAdminAsync();
        var domainId = await NewDomainAsync(shaban, place);
        var domain = await ReadDataAsync<WorkDomainDetailsResponse>(await NameAsync(shaban, domainId, place.Nabil.EmployeeId, WorkDomainRole.Admin));
        var endUrl = $"{DomainsUrl}/{domainId}/staff/{domain.Staff.Single().WorkDomainStaffId}/end";
        await SetOpenAsync(domainId, true);
        await ReadErrorAsync(await shaban.PostAsync(endUrl, null), HttpStatusCode.UnprocessableEntity);

        await SetOpenAsync(domainId, false);
        Assert.Empty((await ReadDataAsync<WorkDomainDetailsResponse>(await shaban.PostAsync(endUrl, null))).Staff);
    }

    [Fact]   // two people save the same role at the same moment
    public async Task AddStaff_Should_SaveTheRoleOnce_WhenTwoPeopleNameTogether()
    {
        var place = await NewPlaceAsync();
        var shaban = await SignInAsAdminAsync();
        var domainId = await NewDomainAsync(shaban, place);

        var answers = await Task.WhenAll(Enumerable.Range(0, 4).Select(_ => NameAsync(shaban, domainId, place.Nabil.EmployeeId, WorkDomainRole.Triage)));

        Assert.Equal(1, answers.Count(a => a.StatusCode == HttpStatusCode.OK));
        Assert.Equal(3, answers.Count(a => a.StatusCode == HttpStatusCode.Conflict));
        Assert.Single(await HistoryAsync(domainId));
    }
    #endregion

    #region Private Methods
    // A code is unique over all companies, so every test needs its own.
    private static string NewCode() => "D" + Guid.NewGuid().ToString("N")[..8].ToUpper();

    private async Task<HttpClient> SignInAsAdminAsync() => await SignInAsync(await CreateLoginAsync(roles: AppRole.SystemAdmin));

    private static Task<HttpResponseMessage> CreateAsync(HttpClient device, int departmentId, string? code)
    {
        return device.PostAsJsonAsync(DomainsUrl, new { departmentId, code, nameEn = "IT", ticketsEnabled = true, evaluationEnabled = true });
    }

    private static async Task<int> NewDomainAsync(HttpClient admin, Place place)
    {
        return (await ReadDataAsync<WorkDomainDetailsResponse>(await CreateAsync(admin, place.DepartmentId, NewCode()), HttpStatusCode.Created)).WorkDomainId;
    }

    private static async Task<WorkDomainDetailsResponse> GetAsync(HttpClient device, int domainId)
    {
        return await ReadDataAsync<WorkDomainDetailsResponse>(await device.GetAsync($"{DomainsUrl}/{domainId}"));
    }

    private static Task<HttpResponseMessage> NameAsync(HttpClient device, int domainId, int employeeId, WorkDomainRole role)
    {
        return device.PostAsJsonAsync($"{DomainsUrl}/{domainId}/staff", new { employeeId, role });
    }

    private static async Task<bool> IsDoneAsync(HttpClient device, int domainId, string key)
    {
        return (await GetAsync(device, domainId)).Checklist.Single(c => c.Key == key).IsDone;
    }

    private static async Task<List<string>> PagesAsync(HttpClient device)
    {
        return [.. (await ReadDataAsync<MyAccessResponse>(await device.GetAsync("api/v1/me/access"))).Pages];
    }

    private static async Task MustWorkAsync(HttpResponseMessage response)
    {
        Assert.True(response.IsSuccessStatusCode, await response.Content.ReadAsStringAsync());
    }

    // Every row of WORK_DOMAIN_STAFF: "mohamed Triage before".
    private async Task<List<string>> HistoryAsync(int domainId)
    {
        await using var context = Api.CreateContext();
        var rows = await context.WorkDomainStaff.Include(s => s.Employee).Where(s => s.WorkDomainId == domainId).OrderBy(s => s.WorkDomainStaffId).ToListAsync();
        return rows.Select(s => $"{s.Employee.NameEn} {s.Role} {(s.ValidTo is null ? "now" : "before")}").ToList();
    }

    // There is no button "Open" yet.
    private async Task SetOpenAsync(int domainId, bool isActive)
    {
        await using var context = Api.CreateContext();
        await context.WorkDomains.Where(w => w.WorkDomainId == domainId).ExecuteUpdateAsync(update => update.SetProperty(w => w.IsActive, isActive));
    }

    private async Task SetTeamActiveAsync(int teamId, bool isActive)
    {
        await using var context = Api.CreateContext();
        await context.Teams.Where(t => t.TeamId == teamId).ExecuteUpdateAsync(update => update.SetProperty(t => t.IsActive, isActive));
    }

    private async Task SetDepartmentAsync(Place place, string code, bool isActive = true)
    {
        await using var context = Api.CreateContext();
        await context.Departments.Where(d => d.DepartmentId == place.DepartmentId)
            .ExecuteUpdateAsync(update => update.SetProperty(d => d.Code, code).SetProperty(d => d.IsActive, isActive));
    }

    // Another department of the same company, with its own manager.
    private async Task<int> AddDepartmentAsync(Place place)
    {
        await using var context = Api.CreateContext();
        var companyId = await context.Departments.Where(d => d.DepartmentId == place.DepartmentId).Select(d => d.CompanyId).SingleAsync();
        var department = new Department { CompanyId = companyId, Code = "FIN", NameEn = "Finance" };
        context.Departments.Add(department);
        await context.SaveChangesAsync();
        return department.DepartmentId;
    }
    #endregion
}
