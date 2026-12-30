#region
using System.Net;
using System.Net.Http.Json;
using ErpSystem.Application.Features.Companies.ChangeOwner;
using ErpSystem.Application.Features.Dashboard.DTOs;
using ErpSystem.Application.Features.Employees.DTOs;
using ErpSystem.Domain.Enums;
using ErpSystem.Domain.Models.Organisation;
using ErpSystem.IntegrationTests.Setup;
using Microsoft.EntityFrameworkCore;
#endregion

namespace ErpSystem.IntegrationTests.Organisation;

// HR-07. The row numbers are those of the table in 02-HR.md.
[Collection(ApiCollection.Name)]
public class ChangeOwnerTests : DepartmentTestBase
{
    public ChangeOwnerTests(ErpSystemApi api) : base(api)
    {
    }

    #region Helpers
    private static readonly DateOnly Today = DateOnly.FromDateTime(DateTime.Now);

    // Nabil, the owner, sits in the department of the place. Here is another department of the same company.
    private async Task<Place> NewDepartmentAsync(Place place, string code)
    {
        var department = new Department { CompanyId = place.Nabil.CompanyId, Code = code, NameEn = code };
        await using var context = Api.CreateContext();
        context.Add(department);
        await context.SaveChangesAsync();
        return place with { DepartmentId = department.DepartmentId };
    }

    private static string CompanyUrl(Place place) => $"api/v1/companies/{place.Nabil.CompanyId}";

    private static Task<HttpResponseMessage> ChangeAsync(Place place, EmployeeResponse newOwner, DateOnly? changedOn, params (EmployeeResponse Report, EmployeeResponse Manager)[] reports)
    {
        return place.Heba.PutAsJsonAsync($"{CompanyUrl(place)}/owner", new
        {
            employeeId = newOwner.EmployeeId,
            changedOn,
            reports = reports.Select(r => new { employeeId = r.Report.EmployeeId, managerEmployeeId = r.Manager.EmployeeId })
        });
    }

    private static async Task<ChangeOwnerResponse> DoneAsync(Task<HttpResponseMessage> request) => await ReadDataAsync<ChangeOwnerResponse>(await request);

    private static async Task<EmployeeResponse> GetAsync(Place place, EmployeeResponse employee) =>
        await ReadDataAsync<EmployeeResponse>(await place.Heba.GetAsync($"{Url}/{employee.EmployeeId}"));

    private async Task<int> OwnersAsync(Place place)
    {
        await using var context = Api.CreateContext();
        return await context.Employees.CountAsync(e => e.CompanyId == place.Nabil.CompanyId && e.PositionLevel == PositionLevel.Owner && e.IsActive);
    }
    #endregion

    #region It works
    [Fact]   // rows 90 to 94: the example of the story
    public async Task Yasser_Should_TakeTheCompany()
    {
        var exec = await NewPlaceAsync();
        var (hr, it) = (await NewDepartmentAsync(exec, "PEOPLE"), await NewDepartmentAsync(exec, "IT"));
        var yasser = await AddAsync(hr, PositionLevel.Manager, "Yasser");
        var tarek = await AddAsync(hr, PositionLevel.Supervisor, "Tarek");
        var ali = await AddAsync(hr, PositionLevel.Employee, "Ali");
        var heba = await AddAsync(it, PositionLevel.Manager, "Heba");
        var former = await AddAsync(it, PositionLevel.Supervisor, "Former");
        await LeaveAsync(former);
        await using (var context = Api.CreateContext())   // she left while she was under the owner
            await context.Employees.Where(e => e.EmployeeId == former.EmployeeId).ExecuteUpdateAsync(update => update
                .SetProperty(e => e.ManagerEmployeeId, exec.Nabil.EmployeeId).SetProperty(e => e.ManagerLevel, PositionLevel.Owner));
        var (nabilDevice, yasserDevice) = (await SignInAsEmployeeAsync(exec.Nabil), await SignInAsEmployeeAsync(yasser));
        var (hebaDevice, tarekDevice) = (await SignInAsEmployeeAsync(heba), await SignInAsEmployeeAsync(tarek));

        // Looking changes nothing.
        var look = await ReadDataAsync<OwnerChangeResponse>(await exec.Heba.GetAsync($"{CompanyUrl(exec)}/owner-change?employeeId={yasser.EmployeeId}"));
        Assert.Equal(("Nabil", "Yasser", true), (look.OldOwner.NameEn, look.NewOwner.NameEn, look.GetsNewCode));
        Assert.Equal(["Heba"], look.MovedEmployees.Select(e => e.NameEn));
        Assert.Equal((yasser.EmployeeId, PositionLevel.Owner), (look.Reports.Single().PossibleManagers.Single().EmployeeId, look.Reports.Single().PossibleManagers.Single().PositionLevel));
        Assert.True((await GetAsync(exec, exec.Nabil)).IsActive);

        var done = await DoneAsync(ChangeAsync(exec, yasser, Today));

        // The new owner: the same record, in the department and with the job title of the old one.
        Assert.Equal((yasser.EmployeeId, PositionLevel.Owner, (int?)null, exec.DepartmentId, exec.Nabil.JobTitleId),
            (done.NewOwner.EmployeeId, done.NewOwner.PositionLevel, done.NewOwner.ManagerEmployeeId, done.NewOwner.DepartmentId, done.NewOwner.JobTitleId));
        Assert.Equal([yasser.EmployeeCode], done.NewOwner.OldCodes);
        Assert.Equal((false, Today), (done.OldOwner.IsActive, done.OldOwner.LeftOn));
        Assert.Equal(1, await OwnersAsync(exec));

        // The people. Tarek had Yasser before and still has him, so nobody tells him anything. Ali stays under Tarek.
        Assert.Equal(["Heba"], done.MovedEmployees.Select(e => e.NameEn));
        Assert.Equal(("Yasser", "Yasser", "Tarek", "Yasser"),
            (await ManagerOfAsync(exec, heba), await ManagerOfAsync(exec, tarek), await ManagerOfAsync(exec, ali), await ManagerOfAsync(exec, former)));
        Assert.Equal(["Yasser Manager before", "Tarek Supervisor now"], await LeadsAsync(hr));

        // The logins and the bell.
        await ReadErrorAsync(await nabilDevice.GetAsync("api/v1/me/access"), HttpStatusCode.Unauthorized);
        Assert.Equal("COMPANY_OWNER", Assert.Single(await BellAsync(yasserDevice)).Type);
        Assert.Equal("MANAGER_CHANGED", Assert.Single(await BellAsync(hebaDevice)).Type);
        Assert.Empty(await BellAsync(tarekDevice));

        // The same sign-in shows the whole company now, and HR has no manager.
        var company = Assert.Single((await ReadDataAsync<DashboardResponse>(await yasserDevice.GetAsync("api/v1/dashboard"))).MyCompanies!);
        Assert.Equal(("Yasser", null, "Heba"), (Manager(exec), Manager(hr), Manager(it)));
        string? Manager(Place place) => company.Departments.Single(d => d.DepartmentId == place.DepartmentId).ManagerName;
        await AddAsync(hr, PositionLevel.Manager, "Sara");
        Assert.Equal("Sara", await ManagerOfAsync(exec, tarek));
    }

    [Fact]   // row 95
    public async Task SupervisorBecomesOwner_Should_AskWhereTheirPeopleGo()
    {
        var place = await NewPlaceAsync();
        var tarek = await AddAsync(place, PositionLevel.Supervisor, "Tarek");
        var omar = await AddAsync(place, PositionLevel.Supervisor, "Omar");
        await AddAsync(place, PositionLevel.Supervisor, "Laila");
        var ali = await AddAsync(place, PositionLevel.Employee, "Ali", tarek);

        var error = await ReadErrorAsync(await ChangeAsync(place, tarek, Today), HttpStatusCode.BadRequest);
        Assert.Contains("Ali", error.Errors!["reports"].Single());
        Assert.Equal((true, "Tarek"), ((await GetAsync(place, place.Nabil)).IsActive, await ManagerOfAsync(place, ali)));   // nothing was saved

        var done = await DoneAsync(ChangeAsync(place, tarek, Today, (ali, omar)));

        Assert.Equal(["Laila", "Omar", "Ali"], done.MovedEmployees.Select(e => e.NameEn));
        Assert.Equal(("Omar", "Tarek"), (await ManagerOfAsync(place, ali), await ManagerOfAsync(place, omar)));
        Assert.Equal((tarek.EmployeeCode, 0), (done.NewOwner.EmployeeCode, done.NewOwner.OldCodes.Count));   // the same department, so the same code
    }
    #endregion

    #region Refused
    [Fact]   // rows 96 and 97
    public async Task Change_Should_BeRefused_When_ThePersonDoesNotFit()
    {
        var place = await NewPlaceAsync();
        var other = await NewPlaceAsync();
        var gone = await AddAsync(place, PositionLevel.Employee, "Gone");
        await LeaveAsync(gone);

        foreach (var wrong in new[] { gone, other.Nabil, place.Nabil, new EmployeeResponse { EmployeeId = int.MaxValue } })
            await ReadErrorAsync(await ChangeAsync(place, wrong, Today), HttpStatusCode.UnprocessableEntity);
        await ReadErrorAsync(await place.Heba.PutAsJsonAsync($"api/v1/companies/{int.MaxValue}/owner", new { employeeId = 1, changedOn = Today }), HttpStatusCode.NotFound);

        await LeaveAsync(place.Nabil);
        var error = await ReadErrorAsync(await place.Heba.GetAsync($"{CompanyUrl(place)}/owner-change?employeeId={gone.EmployeeId}"), HttpStatusCode.UnprocessableEntity);
        Assert.Contains("no owner yet", error.Message);
    }

    [Fact]   // row 98
    public async Task Day_Should_BeChecked()
    {
        var place = await NewPlaceAsync();
        var adham = await AddAsync(place, PositionLevel.Employee, "Adham");
        await using (var context = Api.CreateContext())
            await context.Employees.Where(e => e.EmployeeId == adham.EmployeeId).ExecuteUpdateAsync(update => update.SetProperty(e => e.HireDate, Today.AddDays(-30)));

        foreach (var wrong in new DateOnly?[] { null, Today.AddDays(2) })
            Assert.Equal(["changedOn"], (await ReadErrorAsync(await ChangeAsync(place, adham, wrong), HttpStatusCode.BadRequest)).Errors!.Keys);
        Assert.Contains("Adham", (await ReadErrorAsync(await ChangeAsync(place, adham, Today.AddDays(-31)), HttpStatusCode.UnprocessableEntity)).Message);

        Assert.Equal(Today.AddDays(-5), (await DoneAsync(ChangeAsync(place, adham, Today.AddDays(-5)))).OldOwner.LeftOn);
    }

    [Fact]   // rows 99 and 100
    public async Task OldOwner_Should_NotBeHrThemselves_AndNotComeBackAsASecondOwner()
    {
        var place = await NewPlaceAsync();
        var yasser = await AddAsync(place, PositionLevel.Manager, "Yasser");
        var nabilDevice = await SignInAsEmployeeAsync(place.Nabil, AppRole.HrAdmin, AppRole.Employee);

        await ReadErrorAsync(await ChangeAsync(place with { Heba = nabilDevice }, yasser, Today), HttpStatusCode.UnprocessableEntity);
        await DoneAsync(ChangeAsync(place, yasser, Today));

        await ReadErrorAsync(await place.Heba.PostAsJsonAsync($"{Url}/{place.Nabil.EmployeeId}/activate", new { returnedOn = Today }), HttpStatusCode.UnprocessableEntity);
    }

    [Theory]   // row 101
    [InlineData(AppRole.SystemAdmin)]
    [InlineData(AppRole.Employee)]
    public async Task Change_Should_BeForbidden_When_NotHr(AppRole role)
    {
        var device = await SignInAsync(await CreateLoginAsync(roles: role));

        await ReadErrorAsync(await device.GetAsync("api/v1/companies/1/owner-change?employeeId=1"), HttpStatusCode.Forbidden);
        await ReadErrorAsync(await device.PutAsJsonAsync("api/v1/companies/1/owner", new { employeeId = 1, changedOn = Today }), HttpStatusCode.Forbidden);
    }

    [Fact]   // row 102
    public async Task LastSystemAdmin_Should_NotLeave()
    {
        var place = await NewPlaceAsync();
        var yasser = await AddAsync(place, PositionLevel.Manager, "Yasser");
        await SignInAsEmployeeAsync(place.Nabil, AppRole.SystemAdmin);
        await using var context = Api.CreateContext();
        var login = new Domain.Identity.ApplicationUser { Id = (await context.Employees.SingleAsync(e => e.EmployeeId == place.Nabil.EmployeeId)).UserId!.Value };

        await WithOnlyTheseAdminsAsync([login], async () =>
            await ReadErrorAsync(await ChangeAsync(place, yasser, Today), HttpStatusCode.UnprocessableEntity));

        Assert.Equal((true, PositionLevel.Manager), ((await GetAsync(place, place.Nabil)).IsActive, (await GetAsync(place, yasser)).PositionLevel));   // all of it was taken back
    }
    #endregion

    #region At the same moment
    [Fact]   // row 103
    public async Task TwoNewOwners_Should_NotBothWork_AtTheSameMoment()
    {
        var place = await NewPlaceAsync();
        var yasser = await AddAsync(place, PositionLevel.Manager, "Yasser");
        var it = await NewDepartmentAsync(place, "IT");
        var heba = await AddAsync(it, PositionLevel.Manager, "Heba");

        await Task.WhenAll(ChangeAsync(place, yasser, Today), ChangeAsync(place, heba, Today));

        // The second one comes after the first, so it may replace the first owner. But never two owners, and nobody without a manager.
        Assert.Equal(1, await OwnersAsync(place));
        await NobodyUnderSomebodyWhoLeftAsync(place);
    }

    [Fact]   // row 104
    public async Task NewManager_Should_GetTheNewOwner_AtTheSameMoment()
    {
        var place = await NewPlaceAsync();
        var yasser = await AddAsync(place, PositionLevel.Manager, "Yasser");
        var departments = new List<Place>();
        for (var i = 0; i < 4; i++)
            departments.Add(await NewDepartmentAsync(place, "D" + i));

        var change = ChangeAsync(place, yasser, Today);
        await Task.WhenAll(departments.Select((d, i) => AddAsync(d, PositionLevel.Manager, "Manager " + i)));
        Assert.Equal(HttpStatusCode.OK, (await change).StatusCode);

        await NobodyUnderSomebodyWhoLeftAsync(place);
    }

    private async Task NobodyUnderSomebodyWhoLeftAsync(Place place)
    {
        await using var context = Api.CreateContext();
        Assert.Empty(await context.Employees.Where(e => e.CompanyId == place.Nabil.CompanyId && e.IsActive && !e.Manager!.IsActive && e.ManagerEmployeeId != null).ToListAsync());
    }
    #endregion
}
