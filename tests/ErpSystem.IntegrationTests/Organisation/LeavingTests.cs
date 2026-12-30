#region
using System.Net;
using System.Net.Http.Json;
using ErpSystem.Application.Features.Employees.DTOs;
using ErpSystem.Domain.Enums;
using ErpSystem.IntegrationTests.Setup;
using Microsoft.EntityFrameworkCore;
#endregion

namespace ErpSystem.IntegrationTests.Organisation;

// HR-05. The row numbers are those of the table in 02-HR.md.
[Collection(ApiCollection.Name)]
public class LeavingTests : DepartmentTestBase
{
    public LeavingTests(ErpSystemApi api) : base(api)
    {
    }

    #region Helpers
    private static readonly DateOnly Today = DateOnly.FromDateTime(DateTime.Now);

    private static Task<HttpResponseMessage> DeactivateAsync(HttpClient device, EmployeeResponse employee, DateOnly? leftOn, params (EmployeeResponse Report, EmployeeResponse Manager)[] reports)
    {
        return device.PostAsJsonAsync($"{Url}/{employee.EmployeeId}/deactivate", new
        {
            leftOn,
            reports = reports.Select(r => new { employeeId = r.Report.EmployeeId, managerEmployeeId = r.Manager.EmployeeId })
        });
    }

    private static Task<HttpResponseMessage> ActivateAsync(Place place, EmployeeResponse employee, DateOnly? returnedOn, EmployeeResponse? manager = null)
    {
        return place.Heba.PostAsJsonAsync($"{Url}/{employee.EmployeeId}/activate", new { returnedOn, managerEmployeeId = manager?.EmployeeId });
    }

    private static async Task<EmployeeStatusResponse> DoneAsync(Task<HttpResponseMessage> request) => await ReadDataAsync<EmployeeStatusResponse>(await request);

    private static async Task<EmployeeResponse> GetAsync(Place place, EmployeeResponse employee) =>
        await ReadDataAsync<EmployeeResponse>(await place.Heba.GetAsync($"{Url}/{employee.EmployeeId}"));

    private async Task<Guid> LoginIdAsync(EmployeeResponse employee)
    {
        await using var context = Api.CreateContext();
        return (await context.Employees.Where(e => e.EmployeeId == employee.EmployeeId).Select(e => e.UserId).SingleAsync())!.Value;
    }
    #endregion

    #region Leaving
    [Fact]   // rows 55 and 56
    public async Task Leaving_Should_CloseTheLoginAtOnce_AndKeepTheRecord()
    {
        var place = await NewPlaceAsync();
        var adham = await AddAsync(place, PositionLevel.Employee, "Adham");
        var device = await SignInAsEmployeeAsync(adham);
        Assert.Equal(HttpStatusCode.OK, (await device.GetAsync("api/v1/me/access")).StatusCode);

        var left = (await DoneAsync(DeactivateAsync(place.Heba, adham, Today.AddDays(-3)))).Employee;

        Assert.Equal((false, Today.AddDays(-3), adham.EmployeeCode, "Nabil"), (left.IsActive, left.LeftOn, left.EmployeeCode, left.ManagerName));
        await ReadErrorAsync(await device.GetAsync("api/v1/me/access"), HttpStatusCode.Unauthorized);

        // Not even the system admin can open it now.
        var admin = await SignInAsync(await CreateLoginAsync(roles: AppRole.SystemAdmin));
        await ReadErrorAsync(await admin.PostAsync($"api/v1/users/{await LoginIdAsync(adham)}/enable", null), HttpStatusCode.UnprocessableEntity);
        await ReadErrorAsync(await DeactivateAsync(place.Heba, adham, Today), HttpStatusCode.UnprocessableEntity);   // twice
    }

    [Fact]   // rows 57 and 58
    public async Task Hr_Should_ChooseForThePeopleUnderThem()
    {
        var place = await NewPlaceAsync();
        await AddAsync(place, PositionLevel.Manager, "Yasser");
        var tarek = await AddAsync(place, PositionLevel.Supervisor, "Tarek");
        var omar = await AddAsync(place, PositionLevel.Supervisor, "Omar");
        var laila = await AddAsync(place, PositionLevel.Supervisor, "Laila");
        var ali = await AddAsync(place, PositionLevel.Employee, "Ali", tarek);
        var nour = await AddAsync(place, PositionLevel.Employee, "Nour", tarek);

        var look = await ReadDataAsync<LeavingResponse>(await place.Heba.GetAsync($"{Url}/{tarek.EmployeeId}/leaving"));
        Assert.Equal(["Ali", "Nour"], look.Reports.Select(r => r.NameEn));
        Assert.All(look.Reports, r => Assert.Equal(["Laila", "Omar"], r.PossibleManagers.Select(p => p.NameEn)));

        var error = await ReadErrorAsync(await DeactivateAsync(place.Heba, tarek, Today, (ali, omar)), HttpStatusCode.BadRequest);
        Assert.Contains("Nour", error.Errors!["reports"].Single());
        await ReadErrorAsync(await DeactivateAsync(place.Heba, tarek, Today, (ali, omar), (nour, tarek)), HttpStatusCode.UnprocessableEntity);
        await ReadErrorAsync(await DeactivateAsync(place.Heba, tarek, Today, (ali, omar), (nour, omar), (laila, omar)), HttpStatusCode.Conflict);
        Assert.Equal((true, "Tarek"), ((await GetAsync(place, tarek)).IsActive, await ManagerOfAsync(place, ali)));   // nothing was saved

        var done = await DoneAsync(DeactivateAsync(place.Heba, tarek, Today, (ali, omar), (nour, laila)));

        Assert.Equal(["Ali", "Nour"], done.MovedEmployees.Select(e => e.NameEn));
        Assert.Equal(("Omar", "Laila"), (await ManagerOfAsync(place, ali), await ManagerOfAsync(place, nour)));
        Assert.Equal(["Yasser Manager now", "Tarek Supervisor before", "Omar Supervisor now"], await LeadsAsync(place));
    }

    [Fact]   // rows 59 and 60: the example of the story
    public async Task ManagerLeaves_AndSomebodyInTheCompany_Should_TakeThePlace()
    {
        var place = await NewPlaceAsync();
        var yasser = await AddAsync(place, PositionLevel.Manager, "Yasser");
        var sara = await AddAsync(place, PositionLevel.Supervisor, "Sara");
        var omar = await AddAsync(place, PositionLevel.Supervisor, "Omar");

        // Only the owner fits, so nobody has to choose.
        await DoneAsync(DeactivateAsync(place.Heba, yasser, Today));
        Assert.Equal(("Nabil", "Nabil"), (await ManagerOfAsync(place, sara), await ManagerOfAsync(place, omar)));

        var body = new { jobTitleId = place.Titles[PositionLevel.Manager], reports = Array.Empty<object>() };
        await ReadDataAsync<ChangePositionResponse>(await place.Heba.PutAsJsonAsync($"{Url}/{sara.EmployeeId}/position", body));
        Assert.Equal("Sara", await ManagerOfAsync(place, omar));

        // Yasser comes back: refused while Sara is the manager.
        var error = await ReadErrorAsync(await ActivateAsync(place, yasser, Today), HttpStatusCode.UnprocessableEntity);
        Assert.Contains("Sara", error.Message);
        await ReadErrorAsync(await place.Heba.GetAsync($"{Url}/{yasser.EmployeeId}/returning"), HttpStatusCode.UnprocessableEntity);

        // Sara leaves too. Now the place is free, and Omar moves to Yasser.
        await DoneAsync(DeactivateAsync(place.Heba, sara, Today));
        var back = await DoneAsync(ActivateAsync(place, yasser, Today));
        Assert.Equal((yasser.EmployeeCode, true, "Nabil"), (back.Employee.EmployeeCode, back.Employee.IsActive, back.Employee.ManagerName));
        Assert.Equal(["Omar"], back.MovedEmployees.Select(e => e.NameEn));
        Assert.Equal(("Yasser", "Yasser Manager now"), (await ManagerOfAsync(place, omar), (await LeadsAsync(place)).Last()));
    }

    [Fact]   // row 61
    public async Task Dates_Should_BeChecked()
    {
        var place = await NewPlaceAsync();
        var adham = await AddAsync(place, PositionLevel.Employee, "Adham");
        await using (var context = Api.CreateContext())
            await context.Employees.Where(e => e.EmployeeId == adham.EmployeeId).ExecuteUpdateAsync(update => update.SetProperty(e => e.HireDate, Today.AddDays(-30)));

        foreach (var wrong in new DateOnly?[] { null, Today.AddDays(2) })
            Assert.Equal(["leftOn"], (await ReadErrorAsync(await DeactivateAsync(place.Heba, adham, wrong), HttpStatusCode.BadRequest)).Errors!.Keys);
        await ReadErrorAsync(await DeactivateAsync(place.Heba, adham, Today.AddDays(-31)), HttpStatusCode.UnprocessableEntity);   // before the hire date

        await DoneAsync(DeactivateAsync(place.Heba, adham, Today.AddDays(-10)));
        foreach (var wrong in new DateOnly?[] { null, Today.AddDays(2) })
            Assert.Equal(["returnedOn"], (await ReadErrorAsync(await ActivateAsync(place, adham, wrong), HttpStatusCode.BadRequest)).Errors!.Keys);
        await ReadErrorAsync(await ActivateAsync(place, adham, Today.AddDays(-11)), HttpStatusCode.UnprocessableEntity);   // before he left

        await DoneAsync(ActivateAsync(place, adham, Today.AddDays(-5)));
        await ReadErrorAsync(await DeactivateAsync(place.Heba, adham, Today.AddDays(-6)), HttpStatusCode.UnprocessableEntity);   // before he came back
        await DoneAsync(DeactivateAsync(place.Heba, adham, Today));

        await using var history = Api.CreateContext();
        var exits = await history.EmployeeExits.Where(x => x.EmployeeId == adham.EmployeeId).OrderBy(x => x.EmployeeExitId).ToListAsync();
        Assert.Equal([(Today.AddDays(-10), (DateOnly?)Today.AddDays(-5)), (Today, null)], exits.Select(x => (x.LeftOn, x.ReturnedOn)));
    }

    [Fact]   // row 62
    public async Task Leaving_Should_BeRefused_ForTheOwner_AndForYourself()
    {
        var place = await NewPlaceAsync();
        var mona = await AddAsync(place, PositionLevel.Employee, "Mona");
        var monaDevice = await SignInAsEmployeeAsync(mona, AppRole.HrAdmin, AppRole.Employee);

        await ReadErrorAsync(await DeactivateAsync(place.Heba, place.Nabil, Today), HttpStatusCode.UnprocessableEntity);
        await ReadErrorAsync(await DeactivateAsync(monaDevice, mona, Today), HttpStatusCode.UnprocessableEntity);
        await ReadErrorAsync(await place.Heba.PostAsJsonAsync($"{Url}/999999/deactivate", new { leftOn = Today }), HttpStatusCode.NotFound);
        Assert.True((await GetAsync(place, mona)).IsActive);
    }

    [Fact]   // row 63
    public async Task LastSystemAdmin_Should_NotLeave()
    {
        var place = await NewPlaceAsync();
        var shaban = await AddAsync(place, PositionLevel.Employee, "Shaban");
        var device = await SignInAsEmployeeAsync(shaban, AppRole.SystemAdmin);
        var login = new Domain.Identity.ApplicationUser { Id = await LoginIdAsync(shaban) };

        await WithOnlyTheseAdminsAsync([login], async () =>
            await ReadErrorAsync(await DeactivateAsync(place.Heba, shaban, Today), HttpStatusCode.UnprocessableEntity));

        Assert.True((await GetAsync(place, shaban)).IsActive);   // all of it was taken back
        Assert.Equal(HttpStatusCode.OK, (await device.GetAsync("api/v1/me/access")).StatusCode);
    }

    [Fact]   // row 64
    public async Task SupervisorAndTheirManager_LeavingAtTheSameMoment_Should_LeaveNobodyUnderThem()
    {
        var place = await NewPlaceAsync();
        var yasser = await AddAsync(place, PositionLevel.Manager, "Yasser");
        var sara = await AddAsync(place, PositionLevel.Supervisor, "Sara");
        var nada = await AddAsync(place, PositionLevel.Employee, "Nada");

        var answers = await Task.WhenAll(DeactivateAsync(place.Heba, yasser, Today), DeactivateAsync(place.Heba, sara, Today));

        Assert.All(answers, a => Assert.Equal(HttpStatusCode.OK, a.StatusCode));
        Assert.Equal("Nabil", await ManagerOfAsync(place, nada));
    }
    #endregion

    #region Coming back
    [Fact]   // rows 65 and 66
    public async Task Adham_Should_ComeBack_WithTheSameCode_AndAClosedLogin()
    {
        var place = await NewPlaceAsync();
        var sara = await AddAsync(place, PositionLevel.Supervisor, "Sara");
        var adham = await AddAsync(place, PositionLevel.Employee, "Adham");
        var omar = await AddAsync(place, PositionLevel.Supervisor, "Omar");
        var device = await SignInAsEmployeeAsync(adham);
        var omarDevice = await SignInAsEmployeeAsync(omar);
        var admin = await SignInAsync(await CreateLoginAsync(roles: AppRole.SystemAdmin));
        await DoneAsync(DeactivateAsync(place.Heba, adham, Today.AddDays(-20)));

        var look = await ReadDataAsync<ReturningResponse>(await place.Heba.GetAsync($"{Url}/{adham.EmployeeId}/returning"));
        Assert.Equal((Today.AddDays(-20), PositionLevel.Employee), (look.LeftOn, look.PositionLevel));
        Assert.Equal(["Omar", "Sara"], look.PossibleManagers.Select(p => p.NameEn));

        Assert.Equal(["managerEmployeeId"], (await ReadErrorAsync(await ActivateAsync(place, adham, Today), HttpStatusCode.BadRequest)).Errors!.Keys);
        var back = (await DoneAsync(ActivateAsync(place, adham, Today, omar))).Employee;
        Assert.Equal((adham.EmployeeCode, true, "Omar", (DateOnly?)null), (back.EmployeeCode, back.IsActive, back.ManagerName, back.LeftOn));
        await ReadErrorAsync(await ActivateAsync(place, adham, Today, sara), HttpStatusCode.UnprocessableEntity);   // twice

        // The login waits for the system admin, who finds a message about it.
        await ReadErrorAsync(await device.GetAsync("api/v1/me/access"), HttpStatusCode.Unauthorized);
        var toAdmin = Assert.Single(await BellAsync(admin), n => n.RecordId == adham.EmployeeId);
        Assert.Contains("login is still disabled", toAdmin.Body);
        Assert.Contains(await BellAsync(omarDevice), n => n.Title == "Somebody new reports to you");
        Assert.Equal(HttpStatusCode.OK, (await admin.PostAsync($"api/v1/users/{await LoginIdAsync(adham)}/enable", null)).StatusCode);
    }

    [Fact]   // row 67
    public async Task ComingBack_Should_BeRefused_When_TheJobTitleIsNotActive()
    {
        var place = await NewPlaceAsync();
        var adham = await AddAsync(place, PositionLevel.Employee, "Adham");
        await DoneAsync(DeactivateAsync(place.Heba, adham, Today));
        Assert.Equal(HttpStatusCode.OK, (await place.Heba.PostAsync($"api/v1/job-titles/{place.Titles[PositionLevel.Employee]}/deactivate", null)).StatusCode);

        await ReadErrorAsync(await ActivateAsync(place, adham, Today), HttpStatusCode.UnprocessableEntity);
    }
    #endregion

    #region Who may, and who is told
    [Fact]   // row 68
    public async Task PeopleWithANewManager_Should_BeTold()
    {
        var place = await NewPlaceAsync();
        var sara = await AddAsync(place, PositionLevel.Supervisor, "Sara");
        var nada = await SignInAsEmployeeAsync(await AddAsync(place, PositionLevel.Employee, "Nada"));

        await DoneAsync(DeactivateAsync(place.Heba, sara, Today));

        Assert.Equal("You report to Nabil now.", Assert.Single(await BellAsync(nada)).Body);
    }

    [Fact]   // row 69
    public async Task Leaving_Should_BeRecordedByHrOnly()
    {
        foreach (var role in new[] { AppRole.SystemAdmin, AppRole.Employee })
        {
            var device = await SignInAsync(await CreateLoginAsync(roles: role));
            foreach (var look in new[] { "leaving", "returning" })
                await ReadErrorAsync(await device.GetAsync($"{Url}/1/{look}"), HttpStatusCode.Forbidden);
            foreach (var act in new[] { "deactivate", "activate" })
                await ReadErrorAsync(await device.PostAsJsonAsync($"{Url}/1/{act}", new { }), HttpStatusCode.Forbidden);
        }
    }
    #endregion
}
