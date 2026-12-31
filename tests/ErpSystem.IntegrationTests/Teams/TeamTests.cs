#region
using System.Net;
using System.Net.Http.Json;
using ErpSystem.Application.Common.Models;
using ErpSystem.Application.Features.Employees.DTOs;
using ErpSystem.Application.Features.Me.DTOs;
using ErpSystem.Application.Features.Teams.DTOs;
using ErpSystem.Domain.Enums;
using ErpSystem.Domain.Models.Organisation;
using ErpSystem.IntegrationTests.Organisation;
using ErpSystem.IntegrationTests.Setup;
using Microsoft.EntityFrameworkCore;
#endregion

namespace ErpSystem.IntegrationTests.Teams;

// TM-01. The row numbers are those of the table in 05-Teams.md.
[Collection(ApiCollection.Name)]
public class TeamTests : DepartmentTestBase
{
    public TeamTests(ErpSystemApi api) : base(api)
    {
    }

    #region Helpers
    private const string TeamsUrl = "api/v1/teams";
    private static readonly DateOnly Today = DateOnly.FromDateTime(DateTime.Now);

    // A department with its manager Heba, who is signed in, one supervisor and two employees.
    private sealed record Crew(Place Place, EmployeeResponse Heba, HttpClient HebaDevice, EmployeeResponse Tarek, EmployeeResponse Ali, EmployeeResponse Nour);

    private async Task<Crew> NewCrewAsync()
    {
        var place = await NewPlaceAsync();
        var heba = await AddAsync(place, PositionLevel.Manager, "Heba");
        var tarek = await AddAsync(place, PositionLevel.Supervisor, "Tarek");
        return new Crew(place, heba, await SignInAsEmployeeAsync(heba), tarek, await AddAsync(place, PositionLevel.Employee, "Ali"), await AddAsync(place, PositionLevel.Employee, "Nour"));
    }

    private static async Task<TeamDetailsResponse> CreateAsync(HttpClient device, string nameEn) =>
        await ReadDataAsync<TeamDetailsResponse>(await device.PostAsJsonAsync(TeamsUrl, new { nameEn }), HttpStatusCode.Created);

    private static Task<HttpResponseMessage> AddMembersAsync(HttpClient device, TeamDetailsResponse team, params EmployeeResponse[] people) =>
        device.PostAsJsonAsync($"{TeamsUrl}/{team.TeamId}/members", new { employeeIds = people.Select(p => p.EmployeeId) });

    private static Task<HttpResponseMessage> SetKeyPersonAsync(HttpClient device, TeamDetailsResponse team, EmployeeResponse person) =>
        device.PutAsJsonAsync($"{TeamsUrl}/{team.TeamId}/key-person", new { employeeId = person.EmployeeId });

    private static Task<HttpResponseMessage> ActivateAsync(HttpClient device, TeamDetailsResponse team) => device.PostAsync($"{TeamsUrl}/{team.TeamId}/activate", null);

    private static async Task<TeamDetailsResponse> DoneAsync(Task<HttpResponseMessage> request) => await ReadDataAsync<TeamDetailsResponse>(await request);

    private static async Task<TeamDetailsResponse> GetAsync(HttpClient device, TeamDetailsResponse team) =>
        await ReadDataAsync<TeamDetailsResponse>(await device.GetAsync($"{TeamsUrl}/{team.TeamId}"));

    // An active team. The first person is the Key Person.
    private static async Task<TeamDetailsResponse> NewTeamAsync(Crew crew, string nameEn, params EmployeeResponse[] people)
    {
        var team = await CreateAsync(crew.HebaDevice, nameEn);
        await DoneAsync(AddMembersAsync(crew.HebaDevice, team, people));
        await DoneAsync(SetKeyPersonAsync(crew.HebaDevice, team, people[0]));
        return await DoneAsync(ActivateAsync(crew.HebaDevice, team));
    }

    private async Task<List<string>> EventsAsync(TeamDetailsResponse team)
    {
        await using var context = Api.CreateContext();
        return await context.TeamEvents.Where(e => e.TeamId == team.TeamId).OrderBy(e => e.TeamEventId).Select(e => e.EventType).ToListAsync();
    }

    private static List<string> Names(TeamDetailsResponse team) => team.Members.Select(m => m.NameEn).ToList();
    #endregion

    #region A new team
    [Fact]   // rows 1 to 5: the example of the story
    public async Task Manager_Should_MakeATeam_StepByStep()
    {
        var crew = await NewCrewAsync();
        var aliDevice = await SignInAsEmployeeAsync(crew.Ali);

        var team = await CreateAsync(crew.HebaDevice, "  Tech Support ");
        Assert.Equal(("Tech Support", false, crew.Place.DepartmentId, true), (team.NameEn, team.IsActive, team.DepartmentId, team.CanEdit));

        // Everybody of the department without the manager and the owner.
        var possible = await ReadDataAsync<List<PossibleMemberResponse>>(await crew.HebaDevice.GetAsync($"{TeamsUrl}/{team.TeamId}/possible-members"));
        Assert.Equal(["Ali", "Nour", "Tarek"], possible.Select(p => p.NameEn));

        await ReadErrorAsync(await ActivateAsync(crew.HebaDevice, team), HttpStatusCode.UnprocessableEntity);   // no Key Person yet
        await ReadErrorAsync(await SetKeyPersonAsync(crew.HebaDevice, team, crew.Ali), HttpStatusCode.UnprocessableEntity);   // not a member yet

        Assert.Equal(["Ali", "Tarek"], Names(await DoneAsync(AddMembersAsync(crew.HebaDevice, team, crew.Ali, crew.Tarek))));
        await DoneAsync(SetKeyPersonAsync(crew.HebaDevice, team, crew.Tarek));   // a supervisor can be the Key Person
        var active = await DoneAsync(ActivateAsync(crew.HebaDevice, team));

        Assert.Equal((true, "Tarek", 2), (active.IsActive, active.KeyPersonName, active.MemberCount));
        Assert.Equal(["Tarek", "Ali"], Names(active));   // the Key Person first
        Assert.Equal(["CREATED", "KEY_PERSON_CHANGED", "ACTIVATED"], await EventsAsync(team));
        var message = Assert.Single(await BellAsync(aliDevice));
        Assert.Equal(("TEAM_MEMBER_ADDED", "Tech Support"), (message.Type, message.Body));

        await DoneAsync(ActivateAsync(crew.HebaDevice, team));   // twice changes nothing
        Assert.Equal(3, (await EventsAsync(team)).Count);
    }

    [Fact]   // row 6
    public async Task Supervisor_Should_MakeATeamToo_AndSomebodyCanBeInTwo()
    {
        var crew = await NewCrewAsync();
        var tarekDevice = await SignInAsEmployeeAsync(crew.Tarek);
        Assert.Contains("teams", (await ReadDataAsync<MyAccessResponse>(await tarekDevice.GetAsync("api/v1/me/access"))).Pages);

        var one = await CreateAsync(tarekDevice, "Networks");
        await DoneAsync(AddMembersAsync(tarekDevice, one, crew.Tarek, crew.Ali));
        var two = await CreateAsync(crew.HebaDevice, "Tech Support");
        await DoneAsync(AddMembersAsync(crew.HebaDevice, two, crew.Ali));

        var page = await ReadDataAsync<PagedResult<TeamResponse>>(await tarekDevice.GetAsync(TeamsUrl));
        Assert.Equal([("Networks", 2), ("Tech Support", 1)], page.Items.Select(t => (t.NameEn, t.MemberCount)));
        Assert.DoesNotContain(await BellAsync(tarekDevice), m => m.Type == "TEAM_MEMBER_ADDED");   // he added himself
    }

    [Fact]   // row 7
    public async Task KeyPerson_Should_BeChanged_AndTheOldOneStays()
    {
        var crew = await NewCrewAsync();
        var (aliDevice, nourDevice) = (await SignInAsEmployeeAsync(crew.Ali), await SignInAsEmployeeAsync(crew.Nour));
        var team = await NewTeamAsync(crew, "Tech Support", crew.Ali, crew.Nour);

        var changed = await DoneAsync(SetKeyPersonAsync(crew.HebaDevice, team, crew.Nour));

        Assert.Equal(["Nour", "Ali"], Names(changed));
        Assert.Equal((true, "Nour"), (changed.IsActive, changed.KeyPersonName));
        Assert.Equal("You are not the Key Person of Tech Support any more", (await BellAsync(aliDevice))[0].Title);   // the newest first
        Assert.Equal("You are the Key Person of Tech Support", (await BellAsync(nourDevice))[0].Title);

        // Each period is a row: Ali as member, Key Person, member. Nour as member, Key Person.
        await using var context = Api.CreateContext();
        var rows = await context.TeamMembers.Where(m => m.TeamId == team.TeamId).ToListAsync();
        Assert.Equal((5, 2), (rows.Count, rows.Count(r => r.ValidTo == null)));
        Assert.All(rows.Where(r => r.ValidTo != null), r => Assert.Equal(MembershipEndReason.RoleChanged, r.EndReason));
    }

    [Fact]   // rows 8 and 9
    public async Task Name_Should_BeUsedOnce_AmongTheActiveTeamsOfTheDepartment()
    {
        var crew = await NewCrewAsync();
        var first = await CreateAsync(crew.HebaDevice, "Tech Support");
        var second = await CreateAsync(crew.HebaDevice, "Tech Support");   // both are not active, so it is still fine
        foreach (var team in new[] { first, second })
        {
            await DoneAsync(AddMembersAsync(crew.HebaDevice, team, crew.Ali));
            await DoneAsync(SetKeyPersonAsync(crew.HebaDevice, team, crew.Ali));
        }

        var answers = await Task.WhenAll(ActivateAsync(crew.HebaDevice, first), ActivateAsync(crew.HebaDevice, second));   // at the same moment
        Assert.Equal([HttpStatusCode.OK, HttpStatusCode.Conflict], answers.Select(a => a.StatusCode).Order());
        await ReadErrorAsync(await crew.HebaDevice.PostAsJsonAsync(TeamsUrl, new { nameEn = "tech support" }), HttpStatusCode.Conflict);

        var other = await NewCrewAsync();
        await NewTeamAsync(other, "Tech Support", other.Ali);   // another department
    }
    #endregion

    #region Refused
    [Fact]   // rows 10 and 11
    public async Task Members_Should_ComeFromTheDepartment()
    {
        var crew = await NewCrewAsync();
        var other = await NewCrewAsync();
        var gone = await AddAsync(crew.Place, PositionLevel.Employee, "Gone");
        await LeaveAsync(gone);
        var team = await CreateAsync(crew.HebaDevice, "Tech Support");

        foreach (var wrong in new[] { crew.Heba, crew.Place.Nabil, other.Ali, gone })
            await ReadErrorAsync(await AddMembersAsync(crew.HebaDevice, team, crew.Ali, wrong), HttpStatusCode.UnprocessableEntity);
        Assert.Empty((await GetAsync(crew.HebaDevice, team)).Members);   // not even Ali

        await DoneAsync(AddMembersAsync(crew.HebaDevice, team, crew.Ali));
        await ReadErrorAsync(await AddMembersAsync(crew.HebaDevice, team, crew.Ali), HttpStatusCode.Conflict);
        await ReadErrorAsync(await AddMembersAsync(crew.HebaDevice, team), HttpStatusCode.BadRequest);
        await ReadErrorAsync(await AddMembersAsync(crew.HebaDevice, team, crew.Nour, crew.Nour), HttpStatusCode.BadRequest);
        await ReadErrorAsync(await crew.HebaDevice.PostAsJsonAsync(TeamsUrl, new { nameEn = " " }), HttpStatusCode.BadRequest);
    }

    [Fact]   // rows 12 to 14
    public async Task Others_Should_NotChangeTheTeam()
    {
        var crew = await NewCrewAsync();
        var other = await NewCrewAsync();
        var team = await NewTeamAsync(crew, "Tech Support", crew.Ali);
        var hr = crew.Place.Heba;   // the HR admin of the tests. No employee, so no department

        // HR looks at every department, and changes nothing.
        Assert.False((await GetAsync(hr, team)).CanEdit);
        var page = await ReadDataAsync<PagedResult<TeamResponse>>(await hr.GetAsync($"{TeamsUrl}?departmentId={crew.Place.DepartmentId}&search=tech&isActive=true"));
        Assert.Equal((team.TeamId, "Ali", false), (page.Items.Single().TeamId, page.Items.Single().KeyPersonName, page.Items.Single().CanEdit));
        await ReadErrorAsync(await hr.PostAsJsonAsync(TeamsUrl, new { nameEn = "HR team" }), HttpStatusCode.Forbidden);
        await ReadErrorAsync(await AddMembersAsync(hr, team, crew.Nour), HttpStatusCode.Forbidden);
        await ReadErrorAsync(await SetKeyPersonAsync(hr, team, crew.Ali), HttpStatusCode.Forbidden);
        await ReadErrorAsync(await ActivateAsync(hr, team), HttpStatusCode.Forbidden);

        // The manager of another department does not even see it.
        await ReadErrorAsync(await other.HebaDevice.GetAsync($"{TeamsUrl}/{team.TeamId}"), HttpStatusCode.NotFound);
        await ReadErrorAsync(await AddMembersAsync(other.HebaDevice, team, other.Ali), HttpStatusCode.NotFound);
        Assert.Empty((await ReadDataAsync<PagedResult<TeamResponse>>(await other.HebaDevice.GetAsync($"{TeamsUrl}?departmentId={crew.Place.DepartmentId}"))).Items);

        // A member, and the system admin.
        foreach (var device in new[] { await SignInAsEmployeeAsync(crew.Ali), await SignInAsync(await CreateLoginAsync(roles: AppRole.SystemAdmin)) })
        {
            await ReadErrorAsync(await device.GetAsync(TeamsUrl), HttpStatusCode.Forbidden);
            await ReadErrorAsync(await device.GetAsync($"{TeamsUrl}/{team.TeamId}"), HttpStatusCode.NotFound);
            await ReadErrorAsync(await device.PostAsJsonAsync(TeamsUrl, new { nameEn = "Mine" }), HttpStatusCode.Forbidden);
        }
        await ReadErrorAsync(await Api.CreateDevice().GetAsync(TeamsUrl), HttpStatusCode.Unauthorized);
    }
    #endregion

    #region Somebody leaves the department
    [Fact]   // rows 15 and 16
    public async Task KeyPersonLeaves_Should_KeepTheTeamActive_AndTellThoseWhoLead()
    {
        var crew = await NewCrewAsync();
        var tarekDevice = await SignInAsEmployeeAsync(crew.Tarek);
        var team = await NewTeamAsync(crew, "Tech Support", crew.Ali, crew.Nour);
        var second = await NewTeamAsync(crew, "Networks", crew.Nour, crew.Ali);

        await ReadDataAsync<EmployeeStatusResponse>(await crew.Place.Heba.PostAsJsonAsync($"{Url}/{crew.Ali.EmployeeId}/deactivate", new { leftOn = Today }));

        var now = await GetAsync(crew.HebaDevice, team);
        Assert.Equal((true, null, 1), (now.IsActive, now.KeyPersonName, now.MemberCount));
        Assert.Equal(["Nour"], Names(await GetAsync(crew.HebaDevice, second)));
        Assert.Equal("KEY_PERSON_MISSING", (await EventsAsync(team)).Last());
        foreach (var device in new[] { crew.HebaDevice, tarekDevice })
        {
            var message = Assert.Single(await BellAsync(device), m => m.Type == "KEY_PERSON_MISSING");   // not for Networks: Ali was only a member there
            Assert.Equal(("Tech Support has no Key Person", "teams", (long)team.TeamId), (message.Title, message.PageKey, message.RecordId));
        }

        Assert.Equal("Nour", (await DoneAsync(SetKeyPersonAsync(crew.HebaDevice, team, crew.Nour))).KeyPersonName);

        // Ali comes back, but not into his old teams.
        await ReadDataAsync<EmployeeStatusResponse>(await crew.Place.Heba.PostAsJsonAsync($"{Url}/{crew.Ali.EmployeeId}/activate", new { returnedOn = Today }));
        Assert.Equal(["Nour"], Names(await GetAsync(crew.HebaDevice, team)));
    }

    [Fact]   // row 17
    public async Task Transfer_Should_EndTheMembership()
    {
        var crew = await NewCrewAsync();
        var other = await NewCrewAsync();
        var team = await NewTeamAsync(crew, "Tech Support", crew.Ali, crew.Nour);

        await ReadDataAsync<EmployeeStatusResponse>(await crew.Place.Heba.PostAsJsonAsync($"{Url}/{crew.Nour.EmployeeId}/transfer",
            new { departmentId = other.Place.DepartmentId, jobTitleId = crew.Nour.JobTitleId, transferredOn = Today }));

        Assert.Equal(["Ali"], Names(await GetAsync(crew.HebaDevice, team)));
        Assert.DoesNotContain(await BellAsync(crew.HebaDevice), m => m.Type == "KEY_PERSON_MISSING");
        await using var context = Api.CreateContext();
        Assert.Equal(MembershipEndReason.LeftDepartment, (await context.TeamMembers.SingleAsync(m => m.EmployeeId == crew.Nour.EmployeeId)).EndReason);
    }

    [Fact]   // row 18
    public async Task NewManager_And_NewOwner_Should_LeaveTheirTeams()
    {
        var crew = await NewCrewAsync();
        var team = await NewTeamAsync(crew, "Tech Support", crew.Tarek, crew.Ali, crew.Nour);
        var hr = crew.Place.Heba;

        await ReadDataAsync<EmployeeStatusResponse>(await hr.PostAsJsonAsync($"{Url}/{crew.Heba.EmployeeId}/deactivate", new { leftOn = Today }));
        await ReadDataAsync<ChangePositionResponse>(await hr.PutAsJsonAsync($"{Url}/{crew.Tarek.EmployeeId}/position", new { jobTitleId = crew.Place.Titles[PositionLevel.Manager] }));
        Assert.Equal((null, 2), ((await GetAsync(hr, team)).KeyPersonName, (await GetAsync(hr, team)).MemberCount));

        var answer = await hr.PutAsJsonAsync($"api/v1/companies/{crew.Place.Nabil.CompanyId}/owner", new { employeeId = crew.Nour.EmployeeId, changedOn = Today });
        Assert.Equal(HttpStatusCode.OK, answer.StatusCode);
        Assert.Equal(["Ali"], Names(await GetAsync(hr, team)));
    }

    [Fact]   // row 19
    public async Task MemberWhoMovesAtTheSameMoment_Should_NeverStayInTheTeam()
    {
        var crew = await NewCrewAsync();
        var other = await NewCrewAsync();
        var team = await CreateAsync(crew.HebaDevice, "Tech Support");

        var add = AddMembersAsync(crew.HebaDevice, team, crew.Ali);
        var move = crew.Place.Heba.PostAsJsonAsync($"{Url}/{crew.Ali.EmployeeId}/transfer",
            new { departmentId = other.Place.DepartmentId, jobTitleId = crew.Ali.JobTitleId, transferredOn = Today });

        Assert.Contains((await add).StatusCode, new[] { HttpStatusCode.OK, HttpStatusCode.UnprocessableEntity });
        Assert.Equal(HttpStatusCode.OK, (await move).StatusCode);
        Assert.Empty((await GetAsync(crew.HebaDevice, team)).Members);
    }
    #endregion
}
