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

// TM-01, TM-02 and TM-06. The row numbers are those of the table in 05-Teams.md.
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

    // Opens the team first, as the screen does.
    private static async Task<HttpResponseMessage> UpdateAsync(HttpClient device, TeamDetailsResponse team, string nameEn, string? description = null) =>
        await SaveAsync(device, await GetAsync(device, team), nameEn, description);

    // "opened" = the team as this person saw it.
    private static Task<HttpResponseMessage> SaveAsync(HttpClient device, TeamDetailsResponse opened, string nameEn, string? description = null) =>
        device.PutAsJsonAsync($"{TeamsUrl}/{opened.TeamId}", new { nameEn, description, rowVersion = opened.RowVersion });

    private static Task<HttpResponseMessage> RemoveAsync(HttpClient device, TeamDetailsResponse team, EmployeeResponse person) =>
        device.PostAsync($"{TeamsUrl}/{team.TeamId}/members/{person.EmployeeId}/remove", null);

    private static Task<HttpResponseMessage> DeactivateAsync(HttpClient device, TeamDetailsResponse team, string reason = "Not needed") =>
        device.PostAsJsonAsync($"{TeamsUrl}/{team.TeamId}/deactivate", new { reason });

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

        // The manager of another department does not even see it.
        await ReadErrorAsync(await other.HebaDevice.GetAsync($"{TeamsUrl}/{team.TeamId}"), HttpStatusCode.NotFound);
        await ReadErrorAsync(await AddMembersAsync(other.HebaDevice, team, other.Ali), HttpStatusCode.NotFound);
        Assert.Empty((await ReadDataAsync<PagedResult<TeamResponse>>(await other.HebaDevice.GetAsync($"{TeamsUrl}?departmentId={crew.Place.DepartmentId}"))).Items);   // asking for the department changes nothing

        // HR, somebody of the department who is not in the team, and the system admin.
        foreach (var device in new[] { crew.Place.Heba, await SignInAsEmployeeAsync(crew.Nour), await SignInAsync(await CreateLoginAsync(roles: AppRole.SystemAdmin)) })
        {
            await ReadErrorAsync(await device.GetAsync(TeamsUrl), HttpStatusCode.Forbidden);
            await ReadErrorAsync(await device.GetAsync($"{TeamsUrl}/{team.TeamId}"), HttpStatusCode.NotFound);
            await ReadErrorAsync(await device.PostAsJsonAsync(TeamsUrl, new { nameEn = "Mine" }), HttpStatusCode.Forbidden);
        }
        await ReadErrorAsync(await Api.CreateDevice().GetAsync(TeamsUrl), HttpStatusCode.Unauthorized);
    }
    #endregion

    #region Members and HR
    [Fact]   // rows 38 to 40
    public async Task Member_Should_SeeOnlyTheirOwnTeams_AndChangeNothing()
    {
        var crew = await NewCrewAsync();
        var ali = await SignInAsEmployeeAsync(crew.Ali);
        async Task<List<string>> PagesAsync() => (await ReadDataAsync<MyAccessResponse>(await ali.GetAsync("api/v1/me/access"))).Pages;
        Assert.DoesNotContain("teams", await PagesAsync());

        var mine = await NewTeamAsync(crew, "Tech Support", crew.Tarek, crew.Ali);
        var other = await NewTeamAsync(crew, "Networks", crew.Nour);   // the same department, without Ali

        Assert.Contains("teams", await PagesAsync());
        Assert.Equal("teams", (await BellAsync(ali)).Single(m => m.Type == "TEAM_MEMBER_ADDED").PageKey);
        var row = Assert.Single((await ReadDataAsync<PagedResult<TeamResponse>>(await ali.GetAsync(TeamsUrl))).Items);
        Assert.Equal(("Tech Support", "Tarek", 2, false), (row.NameEn, row.KeyPersonName, row.MemberCount, row.CanEdit));
        var team = await GetAsync(ali, mine);
        Assert.Equal(["Tarek", "Ali"], Names(team));
        Assert.False(team.CanEdit);
        await ReadErrorAsync(await ali.GetAsync($"{TeamsUrl}/{other.TeamId}"), HttpStatusCode.NotFound);

        // No change of any kind, also not of himself.
        await ReadErrorAsync(await ali.GetAsync($"{TeamsUrl}/{mine.TeamId}/possible-members"), HttpStatusCode.Forbidden);
        await ReadErrorAsync(await AddMembersAsync(ali, mine, crew.Nour), HttpStatusCode.Forbidden);
        await ReadErrorAsync(await SetKeyPersonAsync(ali, mine, crew.Ali), HttpStatusCode.Forbidden);
        await ReadErrorAsync(await RemoveAsync(ali, mine, crew.Ali), HttpStatusCode.Forbidden);
        await ReadErrorAsync(await ActivateAsync(ali, mine), HttpStatusCode.Forbidden);

        // The team is closed: it is gone for him, with its reason.
        await DoneAsync(DeactivateAsync(crew.HebaDevice, mine));
        await ReadErrorAsync(await ali.GetAsync($"{TeamsUrl}/{mine.TeamId}"), HttpStatusCode.NotFound);
        await ReadErrorAsync(await ali.GetAsync(TeamsUrl), HttpStatusCode.Forbidden);
        Assert.DoesNotContain("teams", await PagesAsync());
    }

    [Fact]   // rows 36 and 37
    public async Task HrAdmin_Should_SeeOnlyTheTeamsOfTheirOwnDepartment()
    {
        var it = await NewCrewAsync();
        var hr = await NewCrewAsync();
        var itTeam = await NewTeamAsync(it, "Tech Support", it.Ali);
        await NewTeamAsync(hr, "Recruitment", hr.Ali);

        // The supervisor of HR, who has the role HrAdmin too.
        var ahmed = await SignInAsEmployeeAsync(hr.Tarek, AppRole.HrAdmin, AppRole.Employee);
        Assert.Contains("teams", (await ReadDataAsync<MyAccessResponse>(await ahmed.GetAsync("api/v1/me/access"))).Pages);
        Assert.Equal(["Recruitment"], (await ReadDataAsync<PagedResult<TeamResponse>>(await ahmed.GetAsync(TeamsUrl))).Items.Select(t => t.NameEn));
        await ReadErrorAsync(await ahmed.GetAsync($"{TeamsUrl}/{itTeam.TeamId}"), HttpStatusCode.NotFound);
        await ReadErrorAsync(await ahmed.GetAsync($"{TeamsUrl}/{itTeam.TeamId}/possible-members"), HttpStatusCode.NotFound);
        await ReadErrorAsync(await AddMembersAsync(ahmed, itTeam, it.Nour), HttpStatusCode.NotFound);

        // A regular employee of HR with the role HrAdmin leads nobody.
        var nour = await SignInAsEmployeeAsync(hr.Nour, AppRole.HrAdmin, AppRole.Employee);
        Assert.DoesNotContain("teams", (await ReadDataAsync<MyAccessResponse>(await nour.GetAsync("api/v1/me/access"))).Pages);
        await ReadErrorAsync(await nour.GetAsync(TeamsUrl), HttpStatusCode.Forbidden);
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
        var tarekDevice = await SignInAsEmployeeAsync(crew.Tarek);

        await ReadDataAsync<EmployeeStatusResponse>(await hr.PostAsJsonAsync($"{Url}/{crew.Heba.EmployeeId}/deactivate", new { leftOn = Today }));
        await ReadDataAsync<ChangePositionResponse>(await hr.PutAsJsonAsync($"{Url}/{crew.Tarek.EmployeeId}/position", new { jobTitleId = crew.Place.Titles[PositionLevel.Manager] }));
        Assert.Equal((null, 2), ((await GetAsync(tarekDevice, team)).KeyPersonName, (await GetAsync(tarekDevice, team)).MemberCount));

        var answer = await hr.PutAsJsonAsync($"api/v1/companies/{crew.Place.Nabil.CompanyId}/owner", new { employeeId = crew.Nour.EmployeeId, changedOn = Today });
        Assert.Equal(HttpStatusCode.OK, answer.StatusCode);
        Assert.Equal(["Ali"], Names(await GetAsync(tarekDevice, team)));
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

    #region Rename, remove, deactivate
    [Fact]   // rows 20 to 22
    public async Task Team_Should_BeRenamed_WhenTheNameIsFree()
    {
        var crew = await NewCrewAsync();
        var team = await NewTeamAsync(crew, "Tech Support", crew.Ali);
        await NewTeamAsync(crew, "Networks", crew.Nour);

        var renamed = await DoneAsync(UpdateAsync(crew.HebaDevice, team, " IT Support ", "Screens and printers"));
        Assert.Equal(("IT Support", "Screens and printers", true, "Ali"), (renamed.NameEn, renamed.Description, renamed.IsActive, renamed.KeyPersonName));

        await ReadErrorAsync(await UpdateAsync(crew.HebaDevice, team, "networks"), HttpStatusCode.Conflict);
        await ReadErrorAsync(await UpdateAsync(crew.HebaDevice, team, " "), HttpStatusCode.BadRequest);
        Assert.Equal("IT Support", (await GetAsync(crew.HebaDevice, team)).NameEn);

        await DoneAsync(UpdateAsync(crew.HebaDevice, team, "IT Support", "Screens"));   // the same name is not a new name
        Assert.Single(await EventsAsync(team), e => e == "RENAMED");
        await NewTeamAsync(crew, "Tech Support", crew.Ali);   // the old name is free
    }

    [Fact]   // rows 33 to 35
    public async Task Edit_Should_BeRefused_WhenSomebodyElseSavedFirst()
    {
        var crew = await NewCrewAsync();
        var tarekDevice = await SignInAsEmployeeAsync(crew.Tarek);
        var team = await NewTeamAsync(crew, "Tech Support", crew.Ali);
        var (heba, tarek) = (await GetAsync(crew.HebaDevice, team), await GetAsync(tarekDevice, team));   // both open the form

        // Adding people is not a change of the name, so it does not stop Tarek.
        await DoneAsync(AddMembersAsync(crew.HebaDevice, team, crew.Nour));
        await DoneAsync(SaveAsync(tarekDevice, tarek, "IT Support", "Written by Tarek"));

        var error = await ReadErrorAsync(await SaveAsync(crew.HebaDevice, heba, "Tech Support", "Written by Heba"), HttpStatusCode.Conflict);
        Assert.Equal(ErrorCodes.ChangedBySomebodyElse, error.Code);
        var now = await GetAsync(crew.HebaDevice, team);
        Assert.Equal(("IT Support", "Written by Tarek"), (now.NameEn, now.Description));   // Tarek's change is still there
        Assert.Equal("Help Desk", (await DoneAsync(SaveAsync(crew.HebaDevice, now, "Help Desk"))).NameEn);   // she opened it again

        // The answer of a save has the new version, so the same person can save again without opening it.
        var saved = await DoneAsync(SaveAsync(crew.HebaDevice, await GetAsync(crew.HebaDevice, team), "One"));
        await DoneAsync(SaveAsync(crew.HebaDevice, saved, "Two"));

        // At the same moment: one of them wins, and the other one is told.
        var open = await GetAsync(crew.HebaDevice, team);
        var answers = await Task.WhenAll(SaveAsync(crew.HebaDevice, open, "Three"), SaveAsync(tarekDevice, open, "Four"));
        Assert.Equal([HttpStatusCode.OK, HttpStatusCode.Conflict], answers.Select(a => a.StatusCode).Order());

        await ReadErrorAsync(await crew.HebaDevice.PutAsJsonAsync($"{TeamsUrl}/{team.TeamId}", new { nameEn = "No version" }), HttpStatusCode.BadRequest);
        await ReadErrorAsync(await crew.HebaDevice.PutAsJsonAsync($"{TeamsUrl}/{team.TeamId}", new { nameEn = "Wrong version", rowVersion = "?" }), HttpStatusCode.BadRequest);
    }

    [Fact]   // rows 23 to 25
    public async Task Member_Should_BeRemoved_ButNotTheKeyPersonOfAnActiveTeam()
    {
        var crew = await NewCrewAsync();
        var nourDevice = await SignInAsEmployeeAsync(crew.Nour);
        var team = await NewTeamAsync(crew, "Tech Support", crew.Ali, crew.Nour);

        Assert.Equal(["Ali"], Names(await DoneAsync(RemoveAsync(crew.HebaDevice, team, crew.Nour))));
        var message = (await BellAsync(nourDevice))[0];   // the newest first
        Assert.Equal(("TEAM_MEMBER_REMOVED", "You are not in Tech Support any more"), (message.Type, message.Title));
        await ReadErrorAsync(await RemoveAsync(crew.HebaDevice, team, crew.Nour), HttpStatusCode.Conflict);   // twice

        await ReadErrorAsync(await RemoveAsync(crew.HebaDevice, team, crew.Ali), HttpStatusCode.UnprocessableEntity);
        await DoneAsync(AddMembersAsync(crew.HebaDevice, team, crew.Nour));   // a removed person can come again
        await DoneAsync(SetKeyPersonAsync(crew.HebaDevice, team, crew.Nour));
        Assert.Equal(["Nour"], Names(await DoneAsync(RemoveAsync(crew.HebaDevice, team, crew.Ali))));

        // Before the team is activated, the Key Person can go too.
        var draft = await CreateAsync(crew.HebaDevice, "Networks");
        await DoneAsync(AddMembersAsync(crew.HebaDevice, draft, crew.Ali));
        await DoneAsync(SetKeyPersonAsync(crew.HebaDevice, draft, crew.Ali));
        Assert.Empty((await DoneAsync(RemoveAsync(crew.HebaDevice, draft, crew.Ali))).Members);

        await using var context = Api.CreateContext();
        var first = await context.TeamMembers.Where(m => m.TeamId == team.TeamId && m.EmployeeId == crew.Nour.EmployeeId).OrderBy(m => m.TeamMemberId).FirstAsync();
        Assert.Equal((MembershipEndReason.Removed, crew.Heba.EmployeeId), (first.EndReason, first.EndedBy));
    }

    [Fact]   // rows 26 to 29
    public async Task DeactivatedTeam_Should_BeEmpty_AndStartAgainWithNewPeople()
    {
        var crew = await NewCrewAsync();
        var aliDevice = await SignInAsEmployeeAsync(crew.Ali);
        var team = await NewTeamAsync(crew, "Tech Support", crew.Ali, crew.Tarek);

        await ReadErrorAsync(await DeactivateAsync(crew.HebaDevice, team, " "), HttpStatusCode.BadRequest);
        var closed = await DoneAsync(DeactivateAsync(crew.HebaDevice, team, " Joined with Networks "));

        Assert.Equal((false, 0, null), (closed.IsActive, closed.MemberCount, closed.KeyPersonName));
        Assert.Equal(("Joined with Networks", "Heba"), (closed.DeactivationReason, closed.DeactivatedByName));
        Assert.NotNull(closed.DeactivatedAt);
        Assert.Equal("Joined with Networks", (await GetAsync(await SignInAsEmployeeAsync(crew.Tarek), team)).DeactivationReason);
        var message = (await BellAsync(aliDevice))[0];
        Assert.Equal(("TEAM_DEACTIVATED", "The team Tech Support was closed"), (message.Type, message.Title));
        Assert.DoesNotContain(await BellAsync(crew.HebaDevice), m => m.Type == "KEY_PERSON_MISSING");
        await ReadErrorAsync(await DeactivateAsync(crew.HebaDevice, team), HttpStatusCode.Conflict);   // twice

        // Again: nobody is back, so it needs people and a Key Person first.
        await ReadErrorAsync(await ActivateAsync(crew.HebaDevice, team), HttpStatusCode.UnprocessableEntity);
        await DoneAsync(AddMembersAsync(crew.HebaDevice, team, crew.Nour));
        await DoneAsync(SetKeyPersonAsync(crew.HebaDevice, team, crew.Nour));
        var again = await DoneAsync(ActivateAsync(crew.HebaDevice, team));
        Assert.Equal((true, null, null), (again.IsActive, again.DeactivatedAt, again.DeactivationReason));
        Assert.Equal(["Nour"], Names(again));

        await using var context = Api.CreateContext();
        var ended = await context.TeamMembers.Where(m => m.TeamId == team.TeamId && m.EndReason == MembershipEndReason.TeamDeactivated).CountAsync();
        Assert.Equal(2, ended);
        var saved = await context.TeamEvents.SingleAsync(e => e.TeamId == team.TeamId && e.EventType == "DEACTIVATED");
        Assert.Contains("Joined with Networks", saved.DataJson);   // the reason stays, also after the team is active again
    }

    [Fact]   // row 30
    public async Task ReactivatedTeam_Should_NeedAnotherName_WhenItsNameIsUsedNow()
    {
        var crew = await NewCrewAsync();
        var old = await NewTeamAsync(crew, "Tech Support", crew.Ali);
        await DoneAsync(DeactivateAsync(crew.HebaDevice, old));
        await NewTeamAsync(crew, "Tech Support", crew.Nour);

        await DoneAsync(AddMembersAsync(crew.HebaDevice, old, crew.Ali));
        await DoneAsync(SetKeyPersonAsync(crew.HebaDevice, old, crew.Ali));
        await ReadErrorAsync(await ActivateAsync(crew.HebaDevice, old), HttpStatusCode.Conflict);
        await DoneAsync(UpdateAsync(crew.HebaDevice, old, "Second Support"));
        Assert.True((await DoneAsync(ActivateAsync(crew.HebaDevice, old))).IsActive);
    }

    [Fact]   // row 31
    public async Task Others_Should_NotRename_Remove_OrDeactivate()
    {
        var crew = await NewCrewAsync();
        var other = await NewCrewAsync();
        var team = await NewTeamAsync(crew, "Tech Support", crew.Ali, crew.Nour);

        foreach (var (device, status) in new[]
        {
            (crew.Place.Heba, HttpStatusCode.NotFound),   // HR
            (other.HebaDevice, HttpStatusCode.NotFound),   // the manager of another department
            (await SignInAsEmployeeAsync(crew.Ali), HttpStatusCode.Forbidden)   // a member may only look
        })
        {
            await ReadErrorAsync(await SaveAsync(device, team, "Mine"), status);
            await ReadErrorAsync(await RemoveAsync(device, team, crew.Nour), status);
            await ReadErrorAsync(await DeactivateAsync(device, team), status);
        }

        var tarekDevice = await SignInAsEmployeeAsync(crew.Tarek);   // a supervisor may
        await DoneAsync(RemoveAsync(tarekDevice, team, crew.Nour));
        Assert.False((await DoneAsync(DeactivateAsync(tarekDevice, team))).IsActive);
    }

    [Fact]   // row 32
    public async Task Department_Should_BeDeactivated_AfterItsTeams()
    {
        var crew = await NewCrewAsync();
        var hr = crew.Place.Heba;
        var url = $"api/v1/departments/{crew.Place.DepartmentId}/deactivate";
        var team = await NewTeamAsync(crew, "Tech Support", crew.Ali);

        Assert.Contains("teams: 1", (await ReadErrorAsync(await hr.PostAsync(url, null), HttpStatusCode.UnprocessableEntity)).Message);
        await DoneAsync(DeactivateAsync(crew.HebaDevice, team));
        Assert.DoesNotContain("teams", (await ReadErrorAsync(await hr.PostAsync(url, null), HttpStatusCode.UnprocessableEntity)).Message);   // only the people are left
    }
    #endregion
}
