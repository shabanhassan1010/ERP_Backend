#region
using System.Net;
using System.Net.Http.Json;
using ErpSystem.Application.Common.Models;
using ErpSystem.Application.Features.Employees.DTOs;
using ErpSystem.Application.Features.Me.DTOs;
using ErpSystem.Application.Features.Users.DTOs;
using ErpSystem.Domain.Enums;
using ErpSystem.Domain.Models.Organisation;
using ErpSystem.IntegrationTests.Setup;
using Microsoft.EntityFrameworkCore;
#endregion

namespace ErpSystem.IntegrationTests.Users;

// LG-07. The row numbers are those of the table in 01-Login.md.
[Collection(ApiCollection.Name)]
public class EmployeeLoginTests : ApiTestBase
{
    private const string Url = "api/v1/users";

    public EmployeeLoginTests(ErpSystemApi api) : base(api)
    {
    }

    #region Helpers
    private async Task<HttpClient> AdminAsync() => await SignInAsync(await CreateLoginAsync(roles: AppRole.SystemAdmin));
    private static string NewName() => "u" + Guid.NewGuid().ToString("N")[..12];

    // An employee without a login. An owner, because an owner reports to nobody, so one employee is enough.
    private async Task<Employee> NewEmployeeAsync()
    {
        var code = NewName();
        var company = new Company { Code = code, NameEn = "Company " + code };
        var employee = new Employee
        {
            EmployeeCode = code + "-HO-001",
            NameEn = "Nada " + code,
            Company = company,
            Department = new Department { Code = "HO", NameEn = "Head office", Company = company },
            JobTitle = new JobTitle { NameEn = "Owner " + code, PositionLevel = PositionLevel.Owner },
            PositionLevel = PositionLevel.Owner
        };
        await using var context = Api.CreateContext();
        context.Employees.Add(employee);
        await context.SaveChangesAsync();
        return employee;
    }

    private static Task<HttpResponseMessage> PostAsync(HttpClient admin, int employeeId, string userName, string? email = null, string password = Password)
    {
        return admin.PostAsJsonAsync(Url, new { employeeId, userName, email, password });
    }

    private static async Task<List<string>> NeedLoginAsync(HttpClient admin, Employee employee)
    {
        var page = await ReadDataAsync<PagedResult<EmployeeResponse>>(await admin.GetAsync($"api/v1/employees?hasLogin=false&isActive=true&search={employee.EmployeeCode}"));
        return page.Items.Select(e => e.EmployeeCode).ToList();
    }
    #endregion

    #region A login for an employee
    [Fact]   // rows 1 and 2
    public async Task Create_Should_GiveNadaALogin_WithTheEmployeePagesOnly()
    {
        var admin = await AdminAsync();
        var nada = await NewEmployeeAsync();
        var name = NewName();
        Assert.Equal([nada.EmployeeCode], await NeedLoginAsync(admin, nada));

        var response = await PostAsync(admin, nada.EmployeeId, name, name + "@example.com");

        var user = await ReadDataAsync<UserResponse>(response, HttpStatusCode.Created);
        Assert.Equal(["Employee"], user.Roles);
        Assert.Equal((nada.EmployeeId, nada.EmployeeCode, nada.NameEn, true, LoginStatus.Active), (user.EmployeeId, user.EmployeeCode, user.EmployeeName, user.MustChangePassword, user.Status));
        Assert.Empty(await NeedLoginAsync(admin, nada));

        var device = Api.CreateDevice();
        var login = await ReadLoginAsync(await LoginAsync(device, name));
        Assert.True(login.MustChangePassword);
        UseToken(device, login);
        UseToken(device, await ReadLoginAsync(await ChangePasswordAsync(device, Password, "Blue7River")));
        var access = await ReadDataAsync<MyAccessResponse>(await device.GetAsync("api/v1/me/access"));
        Assert.Equal(nada.NameEn, access.DisplayName);
        Assert.Equal(["dashboard", "profile", "tickets"], access.Pages.Order());   // the test employee is an owner, so there is a dashboard
    }

    [Fact]   // rows 3 and 4
    public async Task Create_Should_RefuseATakenOrWrongName_AndLeaveTheEmployeeFree()
    {
        var admin = await AdminAsync();
        var nada = await NewEmployeeAsync();
        var existing = await CreateLoginAsync();

        await ReadErrorAsync(await PostAsync(admin, nada.EmployeeId, existing.UserName!.ToUpper()), HttpStatusCode.Conflict);
        await ReadErrorAsync(await PostAsync(admin, nada.EmployeeId, NewName(), existing.Email), HttpStatusCode.Conflict);
        Assert.Equal(["userName"], (await ReadErrorAsync(await PostAsync(admin, nada.EmployeeId, "nada ali"), HttpStatusCode.BadRequest)).Errors!.Keys);
        Assert.Equal(["password"], (await ReadErrorAsync(await PostAsync(admin, nada.EmployeeId, NewName(), password: "Password1"), HttpStatusCode.BadRequest)).Errors!.Keys);
        Assert.Equal(["employeeId"], (await ReadErrorAsync(await PostAsync(admin, 0, NewName()), HttpStatusCode.BadRequest)).Errors!.Keys);

        Assert.Equal([nada.EmployeeCode], await NeedLoginAsync(admin, nada));
    }

    [Fact]   // row 5
    public async Task Create_Should_Refuse_When_EmployeeLeftOrHasALogin()
    {
        var admin = await AdminAsync();
        var nada = await NewEmployeeAsync();
        var left = await NewEmployeeAsync();
        await using (var context = Api.CreateContext())
            await context.Employees.Where(e => e.EmployeeId == left.EmployeeId).ExecuteUpdateAsync(update => update.SetProperty(e => e.IsActive, false));
        await ReadDataAsync<UserResponse>(await PostAsync(admin, nada.EmployeeId, NewName()), HttpStatusCode.Created);

        foreach (var employeeId in new[] { nada.EmployeeId, left.EmployeeId, 999999 })
            await ReadErrorAsync(await PostAsync(admin, employeeId, NewName()), HttpStatusCode.UnprocessableEntity);
    }

    [Fact]   // row 6
    public async Task Create_Should_LetOnlyOnePass_AndLeaveNoLoginAlone_When_AdminsComeTogether()
    {
        var admin = await AdminAsync();
        var nada = await NewEmployeeAsync();
        var names = Enumerable.Range(0, 5).Select(_ => NewName()).ToList();

        var answers = await Task.WhenAll(names.Select(name => PostAsync(admin, nada.EmployeeId, name)));

        Assert.Single(answers, a => a.StatusCode == HttpStatusCode.Created);
        Assert.All(answers.Where(a => a.StatusCode != HttpStatusCode.Created),
            a => Assert.Contains(a.StatusCode, new[] { HttpStatusCode.Conflict, HttpStatusCode.UnprocessableEntity }));   // 422 when it came a moment later
        await using var context = Api.CreateContext();
        Assert.Equal(1, await context.Users.CountAsync(u => names.Contains(u.UserName!)));
    }
    #endregion

    #region Link a login that was made before its employee
    [Fact]   // rows 7 and 8
    public async Task Link_Should_MakeHebaHrAndEmployee_WithoutANewSignIn()
    {
        var admin = await AdminAsync();
        var login = await CreateLoginAsync(roles: AppRole.HrAdmin);
        var heba = await SignInAsync(login);
        var record = await NewEmployeeAsync();

        var user = await ReadDataAsync<UserResponse>(await admin.PutAsJsonAsync($"{Url}/{login.Id}/employee", new { employeeId = record.EmployeeId }));

        Assert.Equal(["Employee", "HrAdmin"], user.Roles);
        Assert.Equal(record.EmployeeId, user.EmployeeId);

        // Her old token stops, and a refresh gives one that knows the employee.
        await ReadErrorAsync(await heba.GetAsync("api/v1/me/access"), HttpStatusCode.Unauthorized);
        UseToken(heba, await ReadLoginAsync(await heba.PostAsync("api/v1/auth/refresh", null)));
        Assert.Equal(["dashboard", "people", "profile", "teams", "tickets"], (await ReadDataAsync<MyAccessResponse>(await heba.GetAsync("api/v1/me/access"))).Pages.Order());   // the test employee is an owner, so there is a dashboard

        // What she writes from now on carries her name.
        var code = NewName();
        await heba.PostAsJsonAsync("api/v1/companies", new { code, nameEn = "By Heba" });
        await using var context = Api.CreateContext();
        Assert.Equal(record.EmployeeId, (await context.Companies.SingleAsync(c => c.Code == code)).CreatedBy);
    }

    [Fact]   // row 9
    public async Task Link_Should_Refuse_When_OneOfTheTwoIsTaken()
    {
        var admin = await AdminAsync();
        var heba = await CreateLoginAsync(roles: AppRole.HrAdmin);
        var other = await CreateLoginAsync(roles: AppRole.HrAdmin);
        var one = await NewEmployeeAsync();
        var two = await NewEmployeeAsync();
        await ReadDataAsync<UserResponse>(await admin.PutAsJsonAsync($"{Url}/{heba.Id}/employee", new { employeeId = one.EmployeeId }));

        await ReadErrorAsync(await admin.PutAsJsonAsync($"{Url}/{heba.Id}/employee", new { employeeId = two.EmployeeId }), HttpStatusCode.UnprocessableEntity);
        await ReadErrorAsync(await admin.PutAsJsonAsync($"{Url}/{other.Id}/employee", new { employeeId = one.EmployeeId }), HttpStatusCode.UnprocessableEntity);
        await ReadErrorAsync(await admin.PutAsJsonAsync($"{Url}/{Guid.NewGuid()}/employee", new { employeeId = two.EmployeeId }), HttpStatusCode.NotFound);
        await ReadErrorAsync(await admin.PutAsJsonAsync($"{Url}/{other.Id}/employee", new { }), HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Link_Should_LetOnlyOnePass_When_OneLoginGetsTwoEmployeesTogether()
    {
        var admin = await AdminAsync();
        var heba = await CreateLoginAsync(roles: AppRole.HrAdmin);
        var employees = new[] { await NewEmployeeAsync(), await NewEmployeeAsync(), await NewEmployeeAsync() };

        var answers = await Task.WhenAll(employees.Select(e => admin.PutAsJsonAsync($"{Url}/{heba.Id}/employee", new { employeeId = e.EmployeeId })));

        Assert.Single(answers, a => a.StatusCode == HttpStatusCode.OK);
        Assert.All(answers.Where(a => a.StatusCode != HttpStatusCode.OK),
            a => Assert.Contains(a.StatusCode, new[] { HttpStatusCode.Conflict, HttpStatusCode.UnprocessableEntity }));
    }
    #endregion

    #region The list
    [Fact]   // row 10
    public async Task List_Should_ShowTheStatus_AndFindByEmployee_WithoutSecrets()
    {
        var admin = await AdminAsync();
        var nada = await NewEmployeeAsync();
        var user = await ReadDataAsync<UserResponse>(await PostAsync(admin, nada.EmployeeId, NewName()), HttpStatusCode.Created);

        async Task<UserResponse?> FindAsync(string filter = "") =>
            (await ReadDataAsync<PagedResult<UserResponse>>(await admin.GetAsync($"{Url}?search={nada.EmployeeCode}{filter}"))).Items.SingleOrDefault();

        Assert.Equal((user.Id, LoginStatus.Active), ((await FindAsync())!.Id, (await FindAsync())!.Status));
        var login = await ReloadAsync(new() { Id = user.Id });
        await SetLockoutEndAsync(login, DateTimeOffset.UtcNow.AddMinutes(5));
        Assert.Equal(LoginStatus.Locked, (await FindAsync("&isActive=true"))!.Status);
        await SetLockoutEndAsync(login, DateTimeOffset.MaxValue);
        Assert.Equal(LoginStatus.Disabled, (await FindAsync("&isActive=false"))!.Status);
        Assert.Null(await FindAsync("&isActive=true"));

        var text = await (await admin.GetAsync($"{Url}/{user.Id}")).Content.ReadAsStringAsync();
        Assert.Contains("\"status\":\"Disabled\"", text);
        Assert.DoesNotContain("hash", text, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("stamp", text, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]   // row 11
    public async Task Users_Should_BeForTheSystemAdminOnly()
    {
        foreach (var role in new[] { AppRole.HrAdmin, AppRole.Employee })
        {
            var device = await SignInAsync(await CreateLoginAsync(roles: role));
            await ReadErrorAsync(await device.GetAsync(Url), HttpStatusCode.Forbidden);
            await ReadErrorAsync(await device.GetAsync($"{Url}/{Guid.NewGuid()}"), HttpStatusCode.Forbidden);
            await ReadErrorAsync(await PostAsync(device, 1, NewName()), HttpStatusCode.Forbidden);
            await ReadErrorAsync(await device.PutAsJsonAsync($"{Url}/{Guid.NewGuid()}/employee", new { employeeId = 1 }), HttpStatusCode.Forbidden);
        }
    }
    #endregion
}
