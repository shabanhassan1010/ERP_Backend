#region
using System.Net;
using System.Net.Http.Json;
using ErpSystem.Application.Common.Models;
using ErpSystem.Application.Features.Employees.DTOs;
using ErpSystem.Application.Features.Me;
using ErpSystem.Application.Features.Notifications.DTOs;
using ErpSystem.Domain.Enums;
using ErpSystem.Domain.Models.Organisation;
using ErpSystem.IntegrationTests.Setup;
using Microsoft.EntityFrameworkCore;
#endregion

namespace ErpSystem.IntegrationTests.Organisation;

// HR-03. The row numbers are those of the table in 02-HR.md.
[Collection(ApiCollection.Name)]
public class ChangePositionTests : ApiTestBase
{
    private const string Url = "api/v1/employees";

    public ChangePositionTests(ErpSystemApi api) : base(api)
    {
    }

    #region Helpers
    // A company with one department, its owner Nabil, and one job title for each position. Every test has its own.
    private sealed record Place(HttpClient Heba, int DepartmentId, Dictionary<PositionLevel, int> Titles, EmployeeResponse Nabil);

    private async Task<Place> NewPlaceAsync()
    {
        var code = Guid.NewGuid().ToString("N")[..12].ToUpper();
        var department = new Department { Company = new Company { Code = code, NameEn = "Company " + code }, Code = "HR", NameEn = "People" };
        var titles = Enum.GetValues<PositionLevel>().Select(level => new JobTitle { NameEn = $"{level} {code}", PositionLevel = level }).ToList();
        await using var context = Api.CreateContext();
        context.Add(department);
        context.AddRange(titles);
        await context.SaveChangesAsync();

        var heba = await SignInAsync(await CreateLoginAsync(roles: AppRole.HrAdmin));
        var place = new Place(heba, department.DepartmentId, titles.ToDictionary(t => t.PositionLevel, t => t.JobTitleId), null!);
        return place with { Nabil = await AddAsync(place, PositionLevel.Owner, "Nabil") };
    }

    private static async Task<EmployeeResponse> AddAsync(Place place, PositionLevel level, string nameEn, EmployeeResponse? manager = null)
    {
        var body = new { nameEn, departmentId = place.DepartmentId, jobTitleId = place.Titles[level], managerEmployeeId = manager?.EmployeeId };
        return (await ReadDataAsync<CreateEmployeeResponse>(await place.Heba.PostAsJsonAsync(Url, body), HttpStatusCode.Created)).Employee;
    }

    private static Task<HttpResponseMessage> PutAsync(Place place, EmployeeResponse employee, PositionLevel level, EmployeeResponse? manager = null,
                                                      params (EmployeeResponse Report, EmployeeResponse Manager)[] reports)
    {
        return place.Heba.PutAsJsonAsync($"{Url}/{employee.EmployeeId}/position", new
        {
            jobTitleId = place.Titles[level],
            managerEmployeeId = manager?.EmployeeId,
            reports = reports.Select(r => new { employeeId = r.Report.EmployeeId, managerEmployeeId = r.Manager.EmployeeId })
        });
    }

    private static Task<HttpResponseMessage> LookAsync(Place place, EmployeeResponse employee, PositionLevel level)
    {
        return place.Heba.GetAsync($"{Url}/{employee.EmployeeId}/position-change?jobTitleId={place.Titles[level]}");
    }

    private static async Task<string?> ManagerOfAsync(Place place, EmployeeResponse employee)
    {
        return (await ReadDataAsync<EmployeeResponse>(await place.Heba.GetAsync($"{Url}/{employee.EmployeeId}"))).ManagerName;
    }

    // Until HR-05 is written, the tests let somebody leave directly in the database.
    private async Task LeaveAsync(EmployeeResponse employee)
    {
        await using var context = Api.CreateContext();
        await context.Employees.Where(e => e.EmployeeId == employee.EmployeeId).ExecuteUpdateAsync(update => update.SetProperty(e => e.IsActive, false));
    }

    // Every row of HR_DEPARTMENT_ROLE of the department: "Ahmed Manager now", "Sara Supervisor before".
    private async Task<List<string>> LeadsAsync(Place place)
    {
        await using var context = Api.CreateContext();
        var roles = await context.DepartmentRoles.Include(r => r.Employee).Where(r => r.DepartmentId == place.DepartmentId).OrderBy(r => r.DepartmentRoleId).ToListAsync();
        return roles.Select(r => $"{r.Employee.NameEn} {(r.IsManager ? "Manager" : "Supervisor")} {(r.ValidTo is null ? "now" : "before")}").ToList();
    }

    private async Task<HttpClient> SignInAsEmployeeAsync(EmployeeResponse employee)
    {
        var login = await CreateLoginAsync(roles: AppRole.Employee);
        await using (var context = Api.CreateContext())
            await context.Employees.Where(e => e.EmployeeId == employee.EmployeeId).ExecuteUpdateAsync(update => update.SetProperty(e => e.UserId, login.Id));
        return await SignInAsync(login);
    }

    private static async Task<List<NotificationResponse>> BellAsync(HttpClient device)
    {
        return (await ReadDataAsync<PagedResult<NotificationResponse>>(await device.GetAsync("api/v1/me/notifications?pageSize=100"))).Items;
    }
    #endregion

    #region Promotion
    [Fact]   // row 39: the example of the story
    public async Task Adham_Should_BecomeASupervisor_UnderTheManager()
    {
        var place = await NewPlaceAsync();
        await AddAsync(place, PositionLevel.Manager, "Yasser");
        var aldeweky = await AddAsync(place, PositionLevel.Supervisor, "Aldeweky");
        var adham = await AddAsync(place, PositionLevel.Employee, "Adham");
        Assert.Equal("Aldeweky", adham.ManagerName);

        var look = await ReadDataAsync<PositionChangeResponse>(await LookAsync(place, adham, PositionLevel.Supervisor));
        Assert.Equal((PositionLevel.Supervisor, "Yasser", 0, 0), (look.NewPositionLevel, look.PossibleManagers.Single().NameEn, look.Reports.Count, look.WaitingEmployees.Count));
        Assert.Equal("Aldeweky", await ManagerOfAsync(place, adham));   // looking changes nothing

        var changed = await ReadDataAsync<ChangePositionResponse>(await PutAsync(place, adham, PositionLevel.Supervisor));

        Assert.Equal((PositionLevel.Supervisor, "Yasser", adham.EmployeeCode), (changed.Employee.PositionLevel, changed.Employee.ManagerName, changed.Employee.EmployeeCode));
        Assert.Empty(changed.MovedEmployees);
        Assert.Equal(["Yasser Manager now", "Aldeweky Supervisor now"], await LeadsAsync(place));   // the first supervisor keeps the role
        Assert.Equal("Yasser", await ManagerOfAsync(place, aldeweky));
    }

    [Fact]   // row 40
    public async Task WaitingPeople_Should_MoveToThePromotedPerson()
    {
        var place = await NewPlaceAsync();
        await AddAsync(place, PositionLevel.Manager, "Yasser");
        var adham = await AddAsync(place, PositionLevel.Employee, "Adham");
        var nada = await AddAsync(place, PositionLevel.Employee, "Nada");
        Assert.Equal("Yasser", nada.ManagerName);   // no supervisor yet

        var look = await ReadDataAsync<PositionChangeResponse>(await LookAsync(place, adham, PositionLevel.Supervisor));
        Assert.Equal(["Nada"], look.WaitingEmployees.Select(e => e.NameEn));
        var changed = await ReadDataAsync<ChangePositionResponse>(await PutAsync(place, adham, PositionLevel.Supervisor));

        Assert.Equal(["Nada"], changed.MovedEmployees.Select(e => e.NameEn));
        Assert.Equal(("Adham", "Yasser"), (await ManagerOfAsync(place, nada), changed.Employee.ManagerName));
        Assert.Equal(["Yasser Manager now", "Adham Supervisor now"], await LeadsAsync(place));
    }
    #endregion

    #region A new manager
    [Fact]   // row 41
    public async Task NewManager_Should_BeRefused_When_TheDepartmentStillHasOne()
    {
        var place = await NewPlaceAsync();
        await AddAsync(place, PositionLevel.Manager, "Yasser");
        var aldeweky = await AddAsync(place, PositionLevel.Supervisor, "Aldeweky");

        var error = await ReadErrorAsync(await PutAsync(place, aldeweky, PositionLevel.Manager), HttpStatusCode.UnprocessableEntity);

        Assert.Contains("Yasser", error.Message);
        await ReadErrorAsync(await LookAsync(place, aldeweky, PositionLevel.Manager), HttpStatusCode.UnprocessableEntity);
        Assert.Equal("Yasser", await ManagerOfAsync(place, aldeweky));
    }

    [Fact]   // row 42
    public async Task NewManager_Should_TakeTheFreePlace_When_TheOldOneLeft()
    {
        var place = await NewPlaceAsync();
        var yasser = await AddAsync(place, PositionLevel.Manager, "Yasser");
        var aldeweky = await AddAsync(place, PositionLevel.Supervisor, "Aldeweky");
        var adham = await AddAsync(place, PositionLevel.Employee, "Adham");
        await LeaveAsync(yasser);

        var changed = await ReadDataAsync<ChangePositionResponse>(await PutAsync(place, aldeweky, PositionLevel.Manager));

        // Adham was under Aldeweky and there is no supervisor now, so he stays under him and is not in the list.
        Assert.Equal(("Nabil", 0, "Aldeweky"), (changed.Employee.ManagerName, changed.MovedEmployees.Count, await ManagerOfAsync(place, adham)));
        Assert.Equal(["Yasser Manager before", "Aldeweky Supervisor before", "Aldeweky Manager now"], await LeadsAsync(place));
    }

    [Fact]   // row 43
    public async Task TwoNewManagers_AtTheSameMoment_Should_LeaveOne()
    {
        var place = await NewPlaceAsync();
        var sara = await AddAsync(place, PositionLevel.Supervisor, "Sara");
        var omar = await AddAsync(place, PositionLevel.Supervisor, "Omar");

        var answers = await Task.WhenAll(PutAsync(place, sara, PositionLevel.Manager), PutAsync(place, omar, PositionLevel.Manager));

        Assert.Equal([HttpStatusCode.OK, HttpStatusCode.UnprocessableEntity], answers.Select(a => a.StatusCode).Order());
        Assert.Single((await LeadsAsync(place)), lead => lead.EndsWith("Manager now"));
    }
    #endregion

    #region One manager for each department
    [Fact]   // rows 52 and 53
    public async Task NewEmployee_Should_NotBecomeASecondManager()
    {
        var place = await NewPlaceAsync();
        var yasser = await AddAsync(place, PositionLevel.Manager, "Yasser");
        var body = new { nameEn = "Laila", departmentId = place.DepartmentId, jobTitleId = place.Titles[PositionLevel.Manager] };

        var error = await ReadErrorAsync(await place.Heba.PostAsJsonAsync(Url, body), HttpStatusCode.UnprocessableEntity);
        Assert.Contains("Yasser", error.Message);
        await using (var context = Api.CreateContext())
            Assert.False(await context.Employees.AnyAsync(e => e.DepartmentId == place.DepartmentId && e.NameEn == "Laila"));

        await LeaveAsync(yasser);
        var laila = await AddAsync(place, PositionLevel.Manager, "Laila");
        Assert.Equal(["Yasser Manager before", "Laila Manager now"], await LeadsAsync(place));
        Assert.EndsWith("-003", laila.EmployeeCode);   // Nabil 1, Yasser 2: the refused try used no number
    }

    [Fact]   // row 54
    public async Task NewManager_And_Promotion_AtTheSameMoment_Should_LeaveOne()
    {
        var place = await NewPlaceAsync();
        var sara = await AddAsync(place, PositionLevel.Supervisor, "Sara");
        var body = new { nameEn = "Laila", departmentId = place.DepartmentId, jobTitleId = place.Titles[PositionLevel.Manager] };

        var answers = await Task.WhenAll(PutAsync(place, sara, PositionLevel.Manager), place.Heba.PostAsJsonAsync(Url, body), place.Heba.PostAsJsonAsync(Url, body));

        Assert.Equal(2, answers.Count(a => a.StatusCode == HttpStatusCode.UnprocessableEntity));
        await using var context = Api.CreateContext();
        Assert.Equal(1, await context.Employees.CountAsync(e => e.DepartmentId == place.DepartmentId && e.PositionLevel == PositionLevel.Manager && e.IsActive));
    }
    #endregion

    #region The people under this person
    [Fact]   // rows 44 and 45
    public async Task Hr_Should_ChooseForThePeopleUnderThem_When_MoreThanOneFits()
    {
        var place = await NewPlaceAsync();
        var sara = await AddAsync(place, PositionLevel.Supervisor, "Sara");
        var omar = await AddAsync(place, PositionLevel.Supervisor, "Omar");
        var laila = await AddAsync(place, PositionLevel.Supervisor, "Laila");
        var nada = await AddAsync(place, PositionLevel.Employee, "Nada", sara);
        var karim = await AddAsync(place, PositionLevel.Employee, "Karim", sara);

        var look = await ReadDataAsync<PositionChangeResponse>(await LookAsync(place, sara, PositionLevel.Manager));
        Assert.Equal(["Karim", "Nada"], look.Reports.Select(r => r.NameEn));
        Assert.All(look.Reports, r => Assert.Equal(["Laila", "Omar"], r.PossibleManagers.Select(p => p.NameEn)));   // Sara is not a supervisor any more

        // Nothing is saved until every person has an answer.
        var error = await ReadErrorAsync(await PutAsync(place, sara, PositionLevel.Manager, null, (nada, omar)), HttpStatusCode.BadRequest);
        Assert.Contains("Karim", error.Errors!["reports"].Single());
        await ReadErrorAsync(await PutAsync(place, sara, PositionLevel.Manager, null, (nada, omar), (karim, sara)), HttpStatusCode.UnprocessableEntity);
        await ReadErrorAsync(await PutAsync(place, sara, PositionLevel.Manager, null, (nada, omar), (karim, omar), (laila, omar)), HttpStatusCode.Conflict);
        await ReadErrorAsync(await PutAsync(place, sara, PositionLevel.Manager, null, (nada, omar), (nada, laila)), HttpStatusCode.BadRequest);
        Assert.Equal(("Sara", "Sara", "Nabil"), (await ManagerOfAsync(place, nada), await ManagerOfAsync(place, karim), await ManagerOfAsync(place, sara)));

        var changed = await ReadDataAsync<ChangePositionResponse>(await PutAsync(place, sara, PositionLevel.Manager, null, (nada, omar), (karim, laila)));

        // Omar and Laila were under the owner, because there was no manager. Now there is one.
        Assert.Equal(["Karim", "Laila", "Nada", "Omar"], changed.MovedEmployees.Select(e => e.NameEn).Order());
        Assert.Equal(("Omar", "Laila", "Sara", "Sara"), (await ManagerOfAsync(place, nada), await ManagerOfAsync(place, karim), await ManagerOfAsync(place, omar), await ManagerOfAsync(place, laila)));
        Assert.Equal(["Sara Supervisor before", "Sara Manager now", "Omar Supervisor now"], await LeadsAsync(place));
    }

    [Fact]   // row 46
    public async Task PersonWhoLeft_Should_NotStopThePromotion_AndNobodyIsAskedAboutThem()
    {
        var place = await NewPlaceAsync();
        var sara = await AddAsync(place, PositionLevel.Supervisor, "Sara");
        var nada = await AddAsync(place, PositionLevel.Employee, "Nada");
        await LeaveAsync(nada);

        Assert.Empty((await ReadDataAsync<PositionChangeResponse>(await LookAsync(place, sara, PositionLevel.Manager))).Reports);
        Assert.Empty((await ReadDataAsync<ChangePositionResponse>(await PutAsync(place, sara, PositionLevel.Manager))).MovedEmployees);
        Assert.Equal("Sara", await ManagerOfAsync(place, nada));   // her last manager
    }

    [Fact]   // row 47: down
    public async Task Manager_Should_BecomeAnEmployee_UnderSomebodyWhoReportedToThem()
    {
        var place = await NewPlaceAsync();
        var yasser = await AddAsync(place, PositionLevel.Manager, "Yasser");
        var sara = await AddAsync(place, PositionLevel.Supervisor, "Sara");

        var changed = await ReadDataAsync<ChangePositionResponse>(await PutAsync(place, yasser, PositionLevel.Employee));

        Assert.Equal(("Sara", "Nabil"), (changed.Employee.ManagerName, await ManagerOfAsync(place, sara)));
        Assert.Equal(["Sara"], changed.MovedEmployees.Select(e => e.NameEn));
        Assert.Equal(["Yasser Manager before", "Sara Supervisor now"], await LeadsAsync(place));
    }
    #endregion

    #region Checks
    [Fact]   // row 48
    public async Task Change_Should_BeRefused_When_ItIsNotAPromotion()
    {
        var place = await NewPlaceAsync();
        var nada = await AddAsync(place, PositionLevel.Employee, "Nada");
        var karim = await AddAsync(place, PositionLevel.Employee, "Karim");
        await LeaveAsync(karim);

        await ReadErrorAsync(await PutAsync(place, nada, PositionLevel.Employee), HttpStatusCode.UnprocessableEntity);       // the same position
        await ReadErrorAsync(await PutAsync(place, nada, PositionLevel.Owner), HttpStatusCode.UnprocessableEntity);
        await ReadErrorAsync(await PutAsync(place, place.Nabil, PositionLevel.Manager), HttpStatusCode.UnprocessableEntity);
        await ReadErrorAsync(await PutAsync(place, karim, PositionLevel.Supervisor), HttpStatusCode.UnprocessableEntity);    // left the company
        await ReadErrorAsync(await PutAsync(place, nada, PositionLevel.Supervisor, karim), HttpStatusCode.UnprocessableEntity);   // can't report to him
        await ReadErrorAsync(await place.Heba.PutAsJsonAsync($"{Url}/{nada.EmployeeId}/position", new { }), HttpStatusCode.BadRequest);
        await ReadErrorAsync(await place.Heba.PutAsJsonAsync($"{Url}/999999/position", new { jobTitleId = 1 }), HttpStatusCode.NotFound);
        await ReadErrorAsync(await place.Heba.GetAsync($"{Url}/999999/position-change?jobTitleId=1"), HttpStatusCode.NotFound);

        await place.Heba.PostAsync($"api/v1/job-titles/{place.Titles[PositionLevel.Supervisor]}/deactivate", null);
        await ReadErrorAsync(await PutAsync(place, nada, PositionLevel.Supervisor), HttpStatusCode.UnprocessableEntity);
    }

    [Fact]   // row 49
    public async Task Position_Should_BeChangedByHrOnly()
    {
        foreach (var role in new[] { AppRole.SystemAdmin, AppRole.Employee })
        {
            var device = await SignInAsync(await CreateLoginAsync(roles: role));
            await ReadErrorAsync(await device.GetAsync(Url + "/1/position-change?jobTitleId=1"), HttpStatusCode.Forbidden);
            await ReadErrorAsync(await device.PutAsJsonAsync(Url + "/1/position", new { }), HttpStatusCode.Forbidden);
        }
    }
    #endregion

    #region Who is told
    [Fact]   // row 50
    public async Task Everybody_WhoIsTouched_Should_BeTold_AndNobodyElse()
    {
        var place = await NewPlaceAsync();
        var yasser = await SignInAsEmployeeAsync(await AddAsync(place, PositionLevel.Manager, "Yasser"));
        var adhamRecord = await AddAsync(place, PositionLevel.Employee, "Adham");
        var adham = await SignInAsEmployeeAsync(adhamRecord);
        var nada = await SignInAsEmployeeAsync(await AddAsync(place, PositionLevel.Employee, "Nada"));
        var nabil = await SignInAsEmployeeAsync(place.Nabil);
        await AddAsync(place, PositionLevel.Employee, "Karim");   // has no login: skipped
        var before = (await BellAsync(yasser)).Count;

        await ReadDataAsync<ChangePositionResponse>(await PutAsync(place, adhamRecord, PositionLevel.Supervisor));

        var toAdham = Assert.Single(await BellAsync(adham));
        Assert.Equal(("Your job title has changed", PageKeys.Profile), (toAdham.Title, toAdham.PageKey));
        Assert.Contains("you report to Yasser", toAdham.Body);
        Assert.Equal("You report to Adham now.", Assert.Single(await BellAsync(nada)).Body);
        Assert.Empty(await BellAsync(nabil));

        // Yasser was the manager of Adham already, so there is nothing new for him.
        Assert.Equal(before, (await BellAsync(yasser)).Count);
    }

    [Fact]   // row 51
    public async Task NewManager_Should_BeTold_AndTheLoginRolesStay()
    {
        var place = await NewPlaceAsync();
        var yasser = await SignInAsEmployeeAsync(await AddAsync(place, PositionLevel.Manager, "Yasser"));
        await AddAsync(place, PositionLevel.Supervisor, "Aldeweky");
        var adhamRecord = await AddAsync(place, PositionLevel.Employee, "Adham");
        var adham = await SignInAsEmployeeAsync(adhamRecord);

        await ReadDataAsync<ChangePositionResponse>(await PutAsync(place, adhamRecord, PositionLevel.Supervisor));

        Assert.Contains("Adham", Assert.Single(await BellAsync(yasser), n => n.Title == "Somebody new reports to you").Body);
        Assert.Equal(HttpStatusCode.Forbidden, (await adham.GetAsync(Url)).StatusCode);   // still an Employee login, and still signed in
    }
    #endregion
}
