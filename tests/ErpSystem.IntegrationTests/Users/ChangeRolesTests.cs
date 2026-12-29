#region
using System.Net;
using System.Net.Http.Json;
using ErpSystem.Application.Features.Me.DTOs;
using ErpSystem.Application.Features.Users.DTOs;
using ErpSystem.Domain.Enums;
using ErpSystem.Domain.Identity;
using ErpSystem.IntegrationTests.Setup;
using Microsoft.EntityFrameworkCore;
#endregion

namespace ErpSystem.IntegrationTests.Users;

// LG-08. The row numbers are those of the table in 01-Login.md.
[Collection(ApiCollection.Name)]
public class ChangeRolesTests : ApiTestBase
{
    public ChangeRolesTests(ErpSystemApi api) : base(api)
    {
    }

    #region Helpers
    private async Task<HttpClient> AdminAsync() => await SignInAsync(await CreateLoginAsync(roles: AppRole.SystemAdmin));

    private static Task<HttpResponseMessage> PutAsync(HttpClient device, ApplicationUser user, params string[] roles)
    {
        return device.PutAsJsonAsync($"api/v1/users/{user.Id}/roles", new { roles });
    }

    // Heba with an employee record, so she also has the role Employee.
    private async Task<ApplicationUser> NewEmployeeLoginAsync(params AppRole[] otherRoles)
    {
        var login = await CreateLoginAsync(roles: [AppRole.Employee, .. otherRoles]);
        await CreateEmployeeAsync(login, "Heba");
        return login;
    }

    private static Task<HttpResponseMessage> AddCompanyAsync(HttpClient device)
    {
        return device.PostAsJsonAsync("api/v1/companies", new { code = Guid.NewGuid().ToString("N")[..12], nameEn = "By Heba" });
    }

    // What the screen does by itself after a 401.
    private static async Task RefreshAsync(HttpClient device)
    {
        var response = await device.PostAsync("api/v1/auth/refresh", null);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        UseToken(device, await ReadLoginAsync(response));
    }

    private static async Task<IEnumerable<string>> PagesAsync(HttpClient device)
    {
        return (await ReadDataAsync<MyAccessResponse>(await device.GetAsync("api/v1/me/access"))).Pages.Order();
    }

    private async Task<List<string>> RolesInDatabaseAsync(ApplicationUser user)
    {
        await using var context = Api.CreateContext();
        return await context.UserRoles.Where(link => link.UserId == user.Id)
            .Join(context.Roles, link => link.RoleId, role => role.Id, (_, role) => role.Name!).OrderBy(name => name).ToListAsync();
    }

    // Runs the test as if these were the only admins. The others are disabled, and opened again at the end.
    private async Task WithOnlyTheseAdminsAsync(ApplicationUser[] admins, Func<Task> test)
    {
        var keep = admins.Select(a => a.Id).ToList();
        var disabledFrom = DateTimeOffset.UtcNow.AddYears(1);
        await using var context = Api.CreateContext();
        var others = await context.Users
            .Where(u => !keep.Contains(u.Id) && (u.LockoutEnd == null || u.LockoutEnd <= disabledFrom)   // an admin who is locked for 5 minutes still counts
                && context.UserRoles.Any(link => link.UserId == u.Id && context.Roles.Any(r => r.Id == link.RoleId && r.Name == "SystemAdmin")))
            .Select(u => u.Id).ToListAsync();

        Task SetAsync(DateTimeOffset? end) => context.Users.Where(u => others.Contains(u.Id)).ExecuteUpdateAsync(update => update.SetProperty(u => u.LockoutEnd, end));
        await SetAsync(DateTimeOffset.MaxValue);
        try
        {
            await test();
        }
        finally
        {
            await SetAsync(null);
        }
    }
    #endregion

    #region Give and take
    [Fact]   // row 1
    public async Task Give_Should_OpenTheHrPages_WithoutANewSignIn()
    {
        var login = await NewEmployeeLoginAsync();
        var heba = await SignInAsync(login);
        await ReadErrorAsync(await AddCompanyAsync(heba), HttpStatusCode.Forbidden);

        var user = await ReadDataAsync<UserResponse>(await PutAsync(await AdminAsync(), login, "HrAdmin", "Employee"));

        Assert.Equal(["Employee", "HrAdmin"], user.Roles);
        await RefreshAsync(heba);
        Assert.Equal(["people", "profile", "tickets"], await PagesAsync(heba));
        Assert.Equal(HttpStatusCode.Created, (await AddCompanyAsync(heba)).StatusCode);
    }

    [Fact]   // row 2
    public async Task Take_Should_StopHrWorkAtOnce_AndKeepHerSignedIn()
    {
        var login = await NewEmployeeLoginAsync(AppRole.HrAdmin);
        var heba = await SignInAsync(login);
        Assert.Equal(HttpStatusCode.Created, (await AddCompanyAsync(heba)).StatusCode);

        await ReadDataAsync<UserResponse>(await PutAsync(await AdminAsync(), login, "Employee"));

        // Her open token stops, the screen gets a new one, and the same click is refused.
        await ReadErrorAsync(await AddCompanyAsync(heba), HttpStatusCode.Unauthorized);
        await RefreshAsync(heba);
        await ReadErrorAsync(await AddCompanyAsync(heba), HttpStatusCode.Forbidden);

        // She is still an employee: her own pages work, and she can sign in again.
        Assert.Equal(["profile", "tickets"], await PagesAsync(heba));
        await SignInAsync(login);
    }

    [Fact]   // row 7
    public async Task SameRoles_Should_ChangeNothing()
    {
        var login = await NewEmployeeLoginAsync(AppRole.HrAdmin);
        var heba = await SignInAsync(login);

        await ReadDataAsync<UserResponse>(await PutAsync(await AdminAsync(), login, "Employee", "HrAdmin", "HrAdmin"));

        Assert.Equal(HttpStatusCode.Created, (await AddCompanyAsync(heba)).StatusCode);   // the same token still works
    }
    #endregion

    #region Refused
    [Fact]   // rows 3 and 8
    public async Task EmployeeRole_Should_GoWithTheEmployeeRecord()
    {
        var admin = await AdminAsync();
        var employee = await NewEmployeeLoginAsync(AppRole.HrAdmin);
        var withoutRecord = await CreateLoginAsync(roles: AppRole.HrAdmin);

        await ReadErrorAsync(await PutAsync(admin, employee, "HrAdmin"), HttpStatusCode.UnprocessableEntity);
        await ReadErrorAsync(await PutAsync(admin, withoutRecord, "HrAdmin", "Employee"), HttpStatusCode.UnprocessableEntity);

        Assert.Equal(["Employee", "HrAdmin"], await RolesInDatabaseAsync(employee));
        Assert.Equal(["HrAdmin"], await RolesInDatabaseAsync(withoutRecord));
    }

    [Fact]   // row 4
    public async Task LastAdmin_Should_KeepTheRole()
    {
        var login = await NewEmployeeLoginAsync(AppRole.SystemAdmin);
        var admin = await SignInAsync(login);
        await SetLockoutEndAsync(await CreateLoginAsync(roles: AppRole.SystemAdmin), DateTimeOffset.UtcNow.AddMinutes(5));

        await WithOnlyTheseAdminsAsync([login], async () =>
        {
            await ReadErrorAsync(await PutAsync(admin, login, "Employee"), HttpStatusCode.UnprocessableEntity);

            // With a second one, the first may go.
            var second = await NewEmployeeLoginAsync();
            await ReadDataAsync<UserResponse>(await PutAsync(admin, second, "Employee", "SystemAdmin"));
            await ReadDataAsync<UserResponse>(await PutAsync(admin, login, "Employee"));
        });

        Assert.Equal(["Employee"], await RolesInDatabaseAsync(login));
    }

    [Fact]   // row 6
    public async Task TwoAdmins_Should_NotRemoveEachOther_AtTheSameMoment()
    {
        for (var round = 0; round < 5; round++)
        {
            var one = await NewEmployeeLoginAsync(AppRole.SystemAdmin);
            var two = await NewEmployeeLoginAsync(AppRole.SystemAdmin);
            var deviceOne = await SignInAsync(one);
            var deviceTwo = await SignInAsync(two);

            await WithOnlyTheseAdminsAsync([one, two], async () =>
            {
                var answers = await Task.WhenAll(PutAsync(deviceOne, two, "Employee"), PutAsync(deviceTwo, one, "Employee"));

                Assert.Single(answers, a => a.StatusCode == HttpStatusCode.OK);
                var roles = (await RolesInDatabaseAsync(one)).Concat(await RolesInDatabaseAsync(two));
                Assert.Single(roles, role => role == "SystemAdmin");
            });
        }
    }

    [Fact]   // row 5
    public async Task FailedSave_Should_KeepTheOldRoles()
    {
        var admin = await AdminAsync();
        var login = await NewEmployeeLoginAsync(AppRole.HrAdmin);
        await using var context = Api.CreateContext();

        // The roles are saved first and the stamp second. This trigger, in the test database only, breaks the second step.
        await context.Database.ExecuteSqlRawAsync("CREATE TRIGGER TR_Test_Break ON AspNetUsers AFTER UPDATE AS THROW 50000, 'Broken on purpose.', 1;");
        try
        {
            await ReadErrorAsync(await PutAsync(admin, login, "Employee"), HttpStatusCode.InternalServerError);
        }
        finally
        {
            await context.Database.ExecuteSqlRawAsync("DROP TRIGGER TR_Test_Break;");
        }

        Assert.Equal(["Employee", "HrAdmin"], await RolesInDatabaseAsync(login));
    }

    [Fact]   // rows 9 and 10
    public async Task WrongRequests_Should_BeRefused()
    {
        var admin = await AdminAsync();
        var login = await NewEmployeeLoginAsync();

        Assert.Equal(["roles"], (await ReadErrorAsync(await PutAsync(admin, login), HttpStatusCode.BadRequest)).Errors!.Keys);
        await ReadErrorAsync(await admin.PutAsJsonAsync($"api/v1/users/{login.Id}/roles", new { roles = (string[]?)null }), HttpStatusCode.BadRequest);
        await ReadErrorAsync(await admin.PutAsJsonAsync($"api/v1/users/{login.Id}/roles", new { roles = new[] { 99 } }), HttpStatusCode.BadRequest);
        await ReadErrorAsync(await PutAsync(admin, login, "Employee", "Manager"), HttpStatusCode.BadRequest);
        await ReadErrorAsync(await PutAsync(admin, new ApplicationUser { Id = Guid.NewGuid() }, "HrAdmin"), HttpStatusCode.NotFound);

        // HR can't give a role, not even to themselves.
        var hrLogin = await NewEmployeeLoginAsync(AppRole.HrAdmin);
        await ReadErrorAsync(await PutAsync(await SignInAsync(hrLogin), hrLogin, "Employee", "HrAdmin", "SystemAdmin"), HttpStatusCode.Forbidden);
    }
    #endregion
}
