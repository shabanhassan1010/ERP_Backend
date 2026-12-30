#region
using System.Net;
using System.Net.Http.Json;
using ErpSystem.Application.Features.Dashboard.DTOs;
using ErpSystem.Application.Features.Employees.DTOs;
using ErpSystem.Application.Features.Me.DTOs;
using ErpSystem.Domain.Enums;
using ErpSystem.IntegrationTests.Organisation;
using ErpSystem.IntegrationTests.Setup;
using Microsoft.EntityFrameworkCore;
#endregion

namespace ErpSystem.IntegrationTests.Dashboard;

// DB-01. The row numbers are those of the table in 04-Dashboard.md.
[Collection(ApiCollection.Name)]
public class DashboardTests : DepartmentTestBase
{
    private const string DashboardUrl = "api/v1/dashboard";
    private static readonly DateOnly Today = DateOnly.FromDateTime(DateTime.Now);
    private static readonly DateOnly MonthStart = new(Today.Year, Today.Month, 1);

    public DashboardTests(ErpSystemApi api) : base(api)
    {
    }

    #region Helpers
    private static async Task<DashboardResponse> LookAsync(HttpClient device)
    {
        var response = await device.GetAsync(DashboardUrl);
        Assert.True(response.Headers.CacheControl!.NoStore);
        return await ReadDataAsync<DashboardResponse>(response);
    }

    private async Task SetHireDateAsync(EmployeeResponse employee, DateOnly? date)
    {
        await using var context = Api.CreateContext();
        await context.Employees.Where(e => e.EmployeeId == employee.EmployeeId).ExecuteUpdateAsync(update => update.SetProperty(e => e.HireDate, date));
    }

    private static async Task MustWorkAsync(Task<HttpResponseMessage> request) => Assert.Equal(HttpStatusCode.OK, (await request).StatusCode);

    private static Task<HttpResponseMessage> LeaveTodayAsync(Place place, EmployeeResponse employee) =>
        place.Heba.PostAsJsonAsync($"{Url}/{employee.EmployeeId}/deactivate", new { leftOn = Today, reports = Array.Empty<object>() });

    private static List<string> Names(IEnumerable<PersonRow> people) => people.Select(p => p.NameEn).ToList();

    // Which parts did this person get?
    private static string Parts(DashboardResponse d) => string.Join(",", new[]
    {
        d.Logins is null ? null : "logins", d.Companies is null ? null : "companies", d.MyCompanies is null ? null : "company",
        d.MyDepartment is null ? null : "department", d.MyTeam is null ? null : "team"
    }.Where(part => part is not null));
    #endregion

    [Fact]   // rows 1 to 6
    public async Task EachPerson_Should_GetOnlyTheirOwnParts()
    {
        await NewPlaceAsync();   // another company
        var place = await NewPlaceAsync();
        var yasser = await AddAsync(place, PositionLevel.Manager, "Yasser");
        var sara = await AddAsync(place, PositionLevel.Supervisor, "Sara");
        var omar = await AddAsync(place, PositionLevel.Supervisor, "Omar");
        var nada = await AddAsync(place, PositionLevel.Employee, "Nada", sara);
        await AddAsync(place, PositionLevel.Employee, "Karim", omar);

        var owner = await LookAsync(await SignInAsEmployeeAsync(place.Nabil));
        Assert.Equal("company", Parts(owner));
        var company = Assert.Single(owner.MyCompanies!);
        Assert.Equal(6, company.Employees);
        var row = Assert.Single(company.Departments);
        Assert.Equal(("Yasser", 2, 6), (row.ManagerName, row.Supervisors, row.Employees));

        var manager = await LookAsync(await SignInAsEmployeeAsync(yasser));
        Assert.Equal("department", Parts(manager));
        Assert.Equal(["Nabil", "Yasser", "Omar", "Sara", "Karim", "Nada"], Names(manager.MyDepartment!.People));
        Assert.Equal(sara.EmployeeId, manager.MyDepartment.People.Single(p => p.NameEn == "Nada").ManagerEmployeeId);

        // Sara is also in HR, so she gets both. Her team is only the person under her.
        var both = await LookAsync(await SignInAsEmployeeAsync(sara, AppRole.HrAdmin, AppRole.Employee));
        Assert.Equal("companies,team", Parts(both));
        Assert.Equal(["Nada"], Names(both.MyTeam!.People));
        Assert.Contains(both.Companies!, c => c.CompanyId == company.CompanyId);
        Assert.True(both.Companies!.Count > 1);   // HR sees every company

        Assert.Equal("", Parts(await LookAsync(await SignInAsEmployeeAsync(nada))));
        Assert.Equal("logins", Parts(await LookAsync(await SignInAsync(await CreateLoginAsync(roles: AppRole.SystemAdmin)))));
    }

    [Fact]   // rows 7 and 8
    public async Task Promotion_And_Leaving_Should_ChangeTheDashboardAtOnce()
    {
        var place = await NewPlaceAsync();
        var adham = await AddAsync(place, PositionLevel.Employee, "Adham");
        await AddAsync(place, PositionLevel.Employee, "Nada");
        var device = await SignInAsEmployeeAsync(adham);
        Assert.Equal("profile", (await ReadDataAsync<MyAccessResponse>(await device.GetAsync("api/v1/me/access"))).HomePage);

        await MustWorkAsync(place.Heba.PutAsJsonAsync($"{Url}/{adham.EmployeeId}/position", new { jobTitleId = place.Titles[PositionLevel.Supervisor], reports = Array.Empty<object>() }));

        // The same sign-in, without a new token.
        Assert.Equal("dashboard", (await ReadDataAsync<MyAccessResponse>(await device.GetAsync("api/v1/me/access"))).HomePage);
        Assert.Equal(["Nada"], Names((await LookAsync(device)).MyTeam!.People));
    }

    [Fact]   // rows 9 and 10
    public async Task JoinedAndLeft_Should_CountThisMonthOnly()
    {
        var place = await NewPlaceAsync();
        var yasser = await AddAsync(place, PositionLevel.Manager, "Yasser");
        var early = await AddAsync(place, PositionLevel.Employee, "Early");
        var first = await AddAsync(place, PositionLevel.Employee, "First");
        var last = await AddAsync(place, PositionLevel.Employee, "Last");
        await SetHireDateAsync(early, MonthStart.AddDays(-1));   // the last day of the month before
        await SetHireDateAsync(first, MonthStart);
        await SetHireDateAsync(last, Today);
        await MustWorkAsync(LeaveTodayAsync(place, early));
        await MustWorkAsync(LeaveTodayAsync(place, first));
        await MustWorkAsync(place.Heba.PostAsJsonAsync($"{Url}/{first.EmployeeId}/activate", new { returnedOn = Today }));

        var department = (await LookAsync(await SignInAsEmployeeAsync(yasser))).MyDepartment!;
        Assert.Equal(["First", "First", "Last"], department.Joined.Select(j => j.NameEn).Order());   // First was hired, left, and came back
        Assert.Equal(["Early", "First"], department.Left.Select(l => l.NameEn));
        Assert.Equal(["Nabil", "Yasser", "First", "Last"], Names(department.People));

        // The numbers of the company say the same as the names.
        var company = (await LookAsync(await SignInAsEmployeeAsync(place.Nabil))).MyCompanies!.Single();
        Assert.Equal((4, 3, 2, 2), (company.Employees, company.Joined, company.Left, company.WithoutHireDate));   // Nabil and Yasser have no hire date
    }

    [Fact]   // row 11
    public async Task DepartmentWithoutManager_Should_BeCounted()
    {
        var place = await NewPlaceAsync();
        await using (var context = Api.CreateContext())
        {
            var companyId = await context.Departments.Where(d => d.DepartmentId == place.DepartmentId).Select(d => d.CompanyId).SingleAsync();
            context.Departments.Add(new() { CompanyId = companyId, Code = "IT", NameEn = "Technology" });
            context.Departments.Add(new() { CompanyId = companyId, Code = "OLD", NameEn = "Closed", IsActive = false });
            await context.SaveChangesAsync();
        }

        var company = (await LookAsync(await SignInAsEmployeeAsync(place.Nabil))).MyCompanies!.Single();

        // The owner sits in People, so that one has somebody. The closed one is not in the list.
        Assert.Equal([("People", "Nabil"), ("Technology", null)], company.Departments.Select(d => (d.DepartmentName, d.ManagerName)));
        Assert.Equal(1, company.DepartmentsWithoutManager);
    }

    [Fact]   // rows 12 and 13
    public async Task PeopleOfADepartment_Should_BeOpenedOnlyByThoseWhoMay()
    {
        var place = await NewPlaceAsync();
        var other = await NewPlaceAsync();
        var yasser = await AddAsync(place, PositionLevel.Manager, "Yasser");
        var sara = await AddAsync(place, PositionLevel.Supervisor, "Sara");
        string MineUrl() => $"{DashboardUrl}/departments/{place.DepartmentId}";

        foreach (var device in new[] { place.Heba, await SignInAsEmployeeAsync(place.Nabil), await SignInAsEmployeeAsync(yasser) })
            Assert.Equal(["Nabil", "Yasser", "Sara"], Names((await ReadDataAsync<DepartmentDashboard>(await device.GetAsync(MineUrl()))).People));

        // A supervisor, the owner of another company, and the system admin.
        foreach (var device in new[] { await SignInAsEmployeeAsync(sara), await SignInAsEmployeeAsync(other.Nabil), await SignInAsync(await CreateLoginAsync(roles: AppRole.SystemAdmin)) })
            await ReadErrorAsync(await device.GetAsync(MineUrl()), HttpStatusCode.NotFound);
        await ReadErrorAsync(await place.Heba.GetAsync($"{DashboardUrl}/departments/999999"), HttpStatusCode.NotFound);
    }

    [Fact]   // rows 14 and 15: Ak-Group, with AK-Ships under it, and a company under AK-Ships
    public async Task OwnerOfTheMotherCompany_Should_SeeTheCompaniesUnderIt_ButNotTheOtherWay()
    {
        var group = await NewPlaceAsync();
        var ships = await NewPlaceAsync();
        var small = await NewPlaceAsync();
        await using (var context = Api.CreateContext())
        {
            Task PutUnderAsync(Place child, Place mother) => context.Companies
                .Where(c => c.CompanyId == child.Nabil.CompanyId)
                .ExecuteUpdateAsync(update => update.SetProperty(c => c.ParentCompanyId, mother.Nabil.CompanyId));
            await PutUnderAsync(ships, group);
            await PutUnderAsync(small, ships);
        }
        var groupOwner = await SignInAsEmployeeAsync(group.Nabil);
        var shipsOwner = await SignInAsEmployeeAsync(ships.Nabil);

        var seen = (await LookAsync(groupOwner)).MyCompanies!.Select(c => c.CompanyId).ToList();
        Assert.Equal(group.Nabil.CompanyId, seen[0]);   // their own first
        Assert.Equal(new[] { group, ships, small }.Select(p => p.Nabil.CompanyId).Order(), seen.Order());
        Assert.Equal(new[] { ships, small }.Select(p => p.Nabil.CompanyId).Order(), (await LookAsync(shipsOwner)).MyCompanies!.Select(c => c.CompanyId).Order());

        Assert.Equal(HttpStatusCode.OK, (await groupOwner.GetAsync($"{DashboardUrl}/departments/{small.DepartmentId}")).StatusCode);
        await ReadErrorAsync(await shipsOwner.GetAsync($"{DashboardUrl}/departments/{group.DepartmentId}"), HttpStatusCode.NotFound);
    }

    [Fact]   // row 16
    public async Task Logins_Should_BeCounted()
    {
        var admin = await SignInAsync(await CreateLoginAsync(roles: AppRole.SystemAdmin));
        var before = (await LookAsync(admin)).Logins!;

        await CreateLoginAsync(mustChangePassword: true, AppRole.Employee);
        await SetLockoutEndAsync(await CreateLoginAsync(roles: AppRole.Employee), DateTimeOffset.UtcNow.AddMinutes(5));
        await SetLockoutEndAsync(await CreateLoginAsync(mustChangePassword: true, AppRole.Employee), DateTimeOffset.MaxValue);
        await NewPlaceAsync();   // a login for HR, and Nabil without a login

        var after = (await LookAsync(admin)).Logins!;
        Assert.Equal((2, 1, 1, 1, 1), (after.Active - before.Active, after.Locked - before.Locked, after.Disabled - before.Disabled,
            after.FirstPasswordNotChanged - before.FirstPasswordNotChanged, after.EmployeesWithoutLogin - before.EmployeesWithoutLogin));
    }

    [Fact]   // row 17
    public async Task Dashboard_Should_Refuse_When_NotSignedIn()
    {
        await ReadErrorAsync(await Api.CreateDevice().GetAsync(DashboardUrl), HttpStatusCode.Unauthorized);
        await ReadErrorAsync(await Api.CreateDevice().GetAsync($"{DashboardUrl}/departments/1"), HttpStatusCode.Unauthorized);
    }
}
