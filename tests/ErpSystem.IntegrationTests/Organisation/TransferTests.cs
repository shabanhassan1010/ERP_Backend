#region
using System.Net;
using System.Net.Http.Json;
using ErpSystem.Application.Common.Models;
using ErpSystem.Application.Features.Dashboard.DTOs;
using ErpSystem.Application.Features.Employees.DTOs;
using ErpSystem.Domain.Enums;
using ErpSystem.Domain.Models.Organisation;
using ErpSystem.IntegrationTests.Setup;
using Microsoft.EntityFrameworkCore;
#endregion

namespace ErpSystem.IntegrationTests.Organisation;

// HR-04. The row numbers are those of the table in 02-HR.md.
[Collection(ApiCollection.Name)]
public class TransferTests : DepartmentTestBase
{
    public TransferTests(ErpSystemApi api) : base(api)
    {
    }

    #region Helpers
    private static readonly DateOnly Today = DateOnly.FromDateTime(DateTime.Now);

    private static Task<HttpResponseMessage> TransferOnAsync(EmployeeResponse employee, Place to, DateOnly? transferredOn) => to.Heba.PostAsJsonAsync(
        $"{Url}/{employee.EmployeeId}/transfer", new { departmentId = to.DepartmentId, jobTitleId = to.Titles[PositionLevel.Employee], transferredOn });

    // Another department of the same company. The place itself is the HR department.
    private async Task<Place> NewDepartmentAsync(Place place, string code)
    {
        var department = new Department { CompanyId = place.Nabil.CompanyId, Code = code, NameEn = code };
        await using var context = Api.CreateContext();
        context.Add(department);
        await context.SaveChangesAsync();
        return place with { DepartmentId = department.DepartmentId };
    }

    private static Task<HttpResponseMessage> TransferAsync(EmployeeResponse employee, Place to, PositionLevel level = PositionLevel.Employee,
        EmployeeResponse? manager = null, params (EmployeeResponse Report, EmployeeResponse Manager)[] reports)
    {
        return to.Heba.PostAsJsonAsync($"{Url}/{employee.EmployeeId}/transfer", new
        {
            departmentId = to.DepartmentId,
            jobTitleId = to.Titles[level],
            transferredOn = Today,
            managerEmployeeId = manager?.EmployeeId,
            reports = reports.Select(r => new { employeeId = r.Report.EmployeeId, managerEmployeeId = r.Manager.EmployeeId })
        });
    }

    private static async Task<EmployeeStatusResponse> DoneAsync(Task<HttpResponseMessage> request) => await ReadDataAsync<EmployeeStatusResponse>(await request);

    private static async Task<List<string>> SearchAsync(HttpClient device, string url, string text)
    {
        var page = await ReadDataAsync<PagedResult<EmployeeResponse>>(await device.GetAsync($"{url}?search={text}"));
        return page.Items.Select(e => e.EmployeeCode).ToList();
    }

    private static string Code(Place place, string rest) => $"{place.Nabil.EmployeeCode.Split('-')[0]}-{rest}";
    #endregion

    #region One person
    [Fact]   // rows 70 and 71: the example of the story
    public async Task Adham_Should_MoveToIt_WithANewCode_AndTheSameLogin()
    {
        var hr = await NewPlaceAsync();
        var it = await NewDepartmentAsync(hr, "IT");
        await AddAsync(it, PositionLevel.Manager, "Heba");
        await AddAsync(it, PositionLevel.Supervisor, "Aboshady");
        var adham = await AddAsync(hr, PositionLevel.Employee, "Adham");
        var device = await SignInAsEmployeeAsync(adham);

        var look = await ReadDataAsync<PositionChangeResponse>(await hr.Heba.GetAsync(
            $"{Url}/{adham.EmployeeId}/transfer?departmentId={it.DepartmentId}&jobTitleId={it.Titles[PositionLevel.Employee]}"));
        Assert.Equal(["Aboshady"], look.PossibleManagers.Select(p => p.NameEn));
        Assert.Equal(adham.EmployeeCode, (await ReadDataAsync<EmployeeResponse>(await hr.Heba.GetAsync($"{Url}/{adham.EmployeeId}"))).EmployeeCode);   // looking changes nothing

        var moved = (await DoneAsync(TransferAsync(adham, it))).Employee;

        Assert.Equal((adham.EmployeeId, Code(hr, "IT-003"), it.DepartmentId, "Aboshady"), (moved.EmployeeId, moved.EmployeeCode, moved.DepartmentId, moved.ManagerName));
        Assert.Equal([adham.EmployeeCode], moved.OldCodes);

        // The old code still finds him, in the list of employees and in the list of logins.
        Assert.Equal([moved.EmployeeCode], await SearchAsync(hr.Heba, Url, adham.EmployeeCode));
        var admin = await SignInAsync(await CreateLoginAsync(roles: AppRole.SystemAdmin));
        Assert.Equal([moved.EmployeeCode], await SearchAsync(admin, "api/v1/users", adham.EmployeeCode));

        // He stays signed in, and hears about it.
        Assert.Equal(HttpStatusCode.OK, (await device.GetAsync("api/v1/me/access")).StatusCode);
        var message = Assert.Single(await BellAsync(device));
        Assert.Equal("TRANSFERRED", message.Type);
        Assert.Contains(moved.EmployeeCode, message.Body);
    }

    [Fact]   // row 72
    public async Task JobTitle_Should_ChangeInTheSameStep()
    {
        var hr = await NewPlaceAsync();
        var it = await NewDepartmentAsync(hr, "IT");
        await AddAsync(it, PositionLevel.Manager, "Heba");
        var adham = await AddAsync(hr, PositionLevel.Employee, "Adham");

        var moved = (await DoneAsync(TransferAsync(adham, it, PositionLevel.Supervisor))).Employee;

        Assert.Equal((PositionLevel.Supervisor, "Heba"), (moved.PositionLevel, moved.ManagerName));
        Assert.Equal(["Heba Manager now", "Adham Supervisor now"], await LeadsAsync(it));
    }

    [Fact]   // row 73
    public async Task AnotherCompany_Should_GiveItsOwnCode_AndItsOwnOwner()
    {
        var group = await NewPlaceAsync();
        var mahoney = await NewPlaceAsync();
        var adham = await AddAsync(group, PositionLevel.Employee, "Adham");

        var moved = (await DoneAsync(TransferAsync(adham, mahoney))).Employee;

        Assert.Equal((Code(mahoney, "HR-002"), mahoney.Nabil.CompanyId, mahoney.Nabil.EmployeeId), (moved.EmployeeCode, moved.CompanyId, moved.ManagerEmployeeId));
        await ReadErrorAsync(await TransferAsync(moved, group, manager: mahoney.Nabil), HttpStatusCode.UnprocessableEntity);   // the owner of the wrong company
    }

    [Fact]   // rows 74 and 75
    public async Task OldCode_Should_NeverBeGivenAgain()
    {
        var hr = await NewPlaceAsync();
        var it = await NewDepartmentAsync(hr, "IT");
        var adham = await AddAsync(hr, PositionLevel.Employee, "Adham");

        await DoneAsync(TransferAsync(adham, it));
        var back = (await DoneAsync(TransferAsync(adham, hr))).Employee;
        Assert.Equal((Code(hr, "HR-003"), 2), (back.EmployeeCode, back.OldCodes.Count));
        Assert.Equal([Code(hr, "IT-001"), Code(hr, "HR-002")], back.OldCodes);   // newest first

        // Even when the counter of the department is wrong.
        await using (var context = Api.CreateContext())
            await context.Departments.Where(d => d.DepartmentId == hr.DepartmentId).ExecuteUpdateAsync(update => update.SetProperty(d => d.LastEmployeeNumber, 1));
        Assert.Equal(Code(hr, "HR-004"), (await AddAsync(hr, PositionLevel.Employee, "Ali")).EmployeeCode);
    }

    [Fact]   // rows 87 to 89
    public async Task Hr_Should_TypeTheDay()
    {
        var hr = await NewPlaceAsync();
        var it = await NewDepartmentAsync(hr, "IT");
        var adham = await AddAsync(hr, PositionLevel.Employee, "Adham");
        await using (var context = Api.CreateContext())
            await context.Employees.Where(e => e.EmployeeId == adham.EmployeeId).ExecuteUpdateAsync(update => update.SetProperty(e => e.HireDate, Today.AddDays(-30)));

        foreach (var wrong in new DateOnly?[] { null, Today.AddDays(2) })
            Assert.Equal(["transferredOn"], (await ReadErrorAsync(await TransferOnAsync(adham, it, wrong), HttpStatusCode.BadRequest)).Errors!.Keys);
        await ReadErrorAsync(await TransferOnAsync(adham, it, Today.AddDays(-31)), HttpStatusCode.UnprocessableEntity);   // before the hire date

        await DoneAsync(TransferOnAsync(adham, it, Today.AddDays(-10)));
        await using (var context = Api.CreateContext())
            Assert.Equal(Today.AddDays(-10), (await context.EmployeeTransfers.SingleAsync(t => t.EmployeeId == adham.EmployeeId)).TransferredOn);

        // The next move, or the last working day, can't be before this one.
        await ReadErrorAsync(await TransferOnAsync(adham, hr, Today.AddDays(-11)), HttpStatusCode.UnprocessableEntity);
        await ReadErrorAsync(await hr.Heba.PostAsJsonAsync($"{Url}/{adham.EmployeeId}/deactivate", new { leftOn = Today.AddDays(-11) }), HttpStatusCode.UnprocessableEntity);
        await DoneAsync(TransferOnAsync(adham, hr, Today.AddDays(-10)));   // the same day is fine
    }
    #endregion

    #region The people around them
    [Fact]   // rows 76, 77 and 82
    public async Task PeopleUnderThem_Should_StayInTheOldDepartment()
    {
        var hr = await NewPlaceAsync();
        var it = await NewDepartmentAsync(hr, "IT");
        var heba = await AddAsync(it, PositionLevel.Manager, "Heba");
        var tarek = await AddAsync(hr, PositionLevel.Supervisor, "Tarek");
        var omar = await AddAsync(hr, PositionLevel.Supervisor, "Omar");
        await AddAsync(hr, PositionLevel.Supervisor, "Laila");
        var ali = await AddAsync(hr, PositionLevel.Employee, "Ali", tarek);
        var former = await AddAsync(hr, PositionLevel.Employee, "Former", tarek);
        await LeaveAsync(former);
        var (hebaDevice, aliDevice, omarDevice) = (await SignInAsEmployeeAsync(heba), await SignInAsEmployeeAsync(ali), await SignInAsEmployeeAsync(omar));

        // Two people fit for Ali, so HR must choose. Tarek becomes an Employee in IT: his old position must not stop it.
        var error = await ReadErrorAsync(await TransferAsync(tarek, it), HttpStatusCode.BadRequest);
        Assert.Contains("Ali", error.Errors!["reports"].Single());
        Assert.Equal("Tarek", await ManagerOfAsync(hr, ali));   // nothing was saved

        var done = await DoneAsync(TransferAsync(tarek, it, reports: (ali, omar)));

        Assert.Equal(["Ali"], done.MovedEmployees.Select(e => e.NameEn));
        Assert.Equal(("Heba", "Omar", "Nabil"), (done.Employee.ManagerName, await ManagerOfAsync(hr, ali), await ManagerOfAsync(hr, former)));
        Assert.Equal(["Tarek Supervisor before", "Omar Supervisor now"], await LeadsAsync(hr));

        Assert.Equal(["NEW_REPORT"], (await BellAsync(hebaDevice)).Select(m => m.Type));
        Assert.Equal(["MANAGER_CHANGED"], (await BellAsync(aliDevice)).Select(m => m.Type));
        Assert.Empty(await BellAsync(omarDevice));   // the same as at a leaving: Ali is told, not Omar
    }

    [Fact]   // rows 78 and 79
    public async Task Manager_Should_MoveOnlyToAFreePlace()
    {
        var hr = await NewPlaceAsync();
        var it = await NewDepartmentAsync(hr, "IT");
        var yasser = await AddAsync(hr, PositionLevel.Manager, "Yasser");
        var tarek = await AddAsync(hr, PositionLevel.Supervisor, "Tarek");
        var heba = await AddAsync(it, PositionLevel.Manager, "Heba");
        var aboshady = await AddAsync(it, PositionLevel.Supervisor, "Aboshady");

        var error = await ReadErrorAsync(await TransferAsync(yasser, it, PositionLevel.Manager), HttpStatusCode.UnprocessableEntity);
        Assert.Contains("Heba", error.Message);

        await ReadDataAsync<EmployeeStatusResponse>(await hr.Heba.PostAsJsonAsync($"{Url}/{heba.EmployeeId}/deactivate", new { leftOn = Today }));
        var done = await DoneAsync(TransferAsync(yasser, it, PositionLevel.Manager));

        Assert.Equal(["Tarek", "Aboshady"], done.MovedEmployees.Select(e => e.NameEn));
        Assert.Equal(("Nabil", "Nabil", "Yasser"), (done.Employee.ManagerName, await ManagerOfAsync(hr, tarek), await ManagerOfAsync(it, aboshady)));
        Assert.Equal("Yasser Manager now", (await LeadsAsync(it)).Last());
        Assert.Equal("Tarek Supervisor now", (await LeadsAsync(hr)).Last());
    }
    #endregion

    #region Refused
    [Fact]   // row 80
    public async Task Transfer_Should_BeRefused_When_ItMakesNoSense()
    {
        var hr = await NewPlaceAsync();
        var it = await NewDepartmentAsync(hr, "IT");
        var closed = await NewDepartmentAsync(hr, "OLD");
        await using (var context = Api.CreateContext())
            await context.Departments.Where(d => d.DepartmentId == closed.DepartmentId).ExecuteUpdateAsync(update => update.SetProperty(d => d.IsActive, false));
        var adham = await AddAsync(hr, PositionLevel.Employee, "Adham");

        await ReadErrorAsync(await TransferAsync(adham, hr), HttpStatusCode.UnprocessableEntity);                          // there already
        await ReadErrorAsync(await TransferAsync(adham, closed), HttpStatusCode.UnprocessableEntity);
        await ReadErrorAsync(await TransferAsync(adham, it with { DepartmentId = int.MaxValue }), HttpStatusCode.UnprocessableEntity);
        await ReadErrorAsync(await TransferAsync(adham, it, PositionLevel.Owner), HttpStatusCode.UnprocessableEntity);
        await ReadErrorAsync(await TransferAsync(hr.Nabil, it), HttpStatusCode.UnprocessableEntity);                       // the owner
        await ReadErrorAsync(await TransferAsync(new EmployeeResponse { EmployeeId = int.MaxValue }, it), HttpStatusCode.NotFound);
        var error = await ReadErrorAsync(await hr.Heba.PostAsJsonAsync($"{Url}/{adham.EmployeeId}/transfer", new { }), HttpStatusCode.BadRequest);
        Assert.Equal(["departmentId", "jobTitleId", "transferredOn"], error.Errors!.Keys.Order());

        await LeaveAsync(adham);
        await ReadErrorAsync(await TransferAsync(adham, it), HttpStatusCode.UnprocessableEntity);
    }

    [Theory]   // row 81
    [InlineData(AppRole.SystemAdmin)]
    [InlineData(AppRole.Employee)]
    public async Task Transfer_Should_BeForbidden_When_NotHr(AppRole role)
    {
        var device = await SignInAsync(await CreateLoginAsync(roles: role));

        await ReadErrorAsync(await device.GetAsync($"{Url}/1/transfer?departmentId=1&jobTitleId=1"), HttpStatusCode.Forbidden);
        await ReadErrorAsync(await device.PostAsJsonAsync($"{Url}/1/transfer", new { departmentId = 1, jobTitleId = 1 }), HttpStatusCode.Forbidden);
    }
    #endregion

    #region At the same moment
    [Fact]   // row 83
    public async Task TwoManagers_Should_NotTakeTheSamePlace_AtTheSameMoment()
    {
        var hr = await NewPlaceAsync();
        var (it, sales) = (await NewDepartmentAsync(hr, "IT"), await NewDepartmentAsync(hr, "SALES"));
        var yasser = await AddAsync(hr, PositionLevel.Manager, "Yasser");
        var sara = await AddAsync(sales, PositionLevel.Manager, "Sara");

        var answers = await Task.WhenAll(TransferAsync(yasser, it, PositionLevel.Manager), TransferAsync(sara, it, PositionLevel.Manager));

        Assert.Equal([HttpStatusCode.OK, HttpStatusCode.UnprocessableEntity], answers.Select(a => a.StatusCode).Order());
        Assert.Single(await LeadsAsync(it), lead => lead.EndsWith("Manager now"));
    }

    [Fact]   // row 84: the locks are taken in the same order, so nobody waits forever
    public async Task OppositeTransfers_Should_BothWork_AtTheSameMoment()
    {
        var hr = await NewPlaceAsync();
        var it = await NewDepartmentAsync(hr, "IT");
        var people = new List<(EmployeeResponse Employee, Place To)>();
        for (var i = 0; i < 4; i++)
        {
            people.Add((await AddAsync(hr, PositionLevel.Employee, "From HR " + i), it));
            people.Add((await AddAsync(it, PositionLevel.Employee, "From IT " + i), hr));
        }

        var done = await Task.WhenAll(people.Select(p => DoneAsync(TransferAsync(p.Employee, p.To))));

        Assert.Equal(8, done.Select(d => d.Employee.EmployeeCode).Distinct().Count());
    }

    [Fact]   // row 85
    public async Task SamePerson_Should_MoveOnce_When_TwoScreensSaveAtTheSameMoment()
    {
        var hr = await NewPlaceAsync();
        var (it, sales) = (await NewDepartmentAsync(hr, "IT"), await NewDepartmentAsync(hr, "SALES"));
        var adham = await AddAsync(hr, PositionLevel.Employee, "Adham");

        var answers = await Task.WhenAll(TransferAsync(adham, it), TransferAsync(adham, sales));

        // The second one hears it, or it came after the first one had finished and moved him again.
        Assert.All(answers, a => Assert.Contains(a.StatusCode, new[] { HttpStatusCode.OK, HttpStatusCode.Conflict }));
        var now = await ReadDataAsync<EmployeeResponse>(await hr.Heba.GetAsync($"{Url}/{adham.EmployeeId}"));
        Assert.Equal(answers.Count(a => a.StatusCode == HttpStatusCode.OK), now.OldCodes.Count);
    }
    #endregion

    [Fact]   // row 86
    public async Task Dashboard_Should_CountWhoMovedInAndOut()
    {
        var hr = await NewPlaceAsync();
        var it = await NewDepartmentAsync(hr, "IT");
        var adham = await AddAsync(hr, PositionLevel.Employee, "Adham");
        await DoneAsync(TransferAsync(adham, it));

        async Task<DepartmentDashboard> LookAsync(Place place) =>
            await ReadDataAsync<DepartmentDashboard>(await hr.Heba.GetAsync($"api/v1/dashboard/departments/{place.DepartmentId}"));
        var (from, to) = (await LookAsync(hr), await LookAsync(it));

        Assert.Equal((0, 1), (from.MovedIn.Count, from.MovedOut.Count));
        Assert.Equal(("Adham", Code(hr, "IT-001")), (to.MovedIn.Single().NameEn, to.MovedIn.Single().EmployeeCode));
        Assert.Empty(to.MovedOut);
    }
}
