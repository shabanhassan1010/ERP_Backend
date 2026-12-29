#region
using System.Net;
using System.Net.Http.Json;
using ErpSystem.Application.Common.Models;
using ErpSystem.Application.Features.Employees.DTOs;
using ErpSystem.Application.Features.Notifications.DTOs;
using ErpSystem.Application.Features.Users.DTOs;
using ErpSystem.Domain.Enums;
using ErpSystem.Domain.Identity;
using ErpSystem.Domain.Models.Organisation;
using ErpSystem.IntegrationTests.Setup;
using Microsoft.EntityFrameworkCore;
#endregion

namespace ErpSystem.IntegrationTests.Notifications;

// NT-01. The row numbers are those of the table in 03-Notifications.md.
[Collection(ApiCollection.Name)]
public class NotificationTests : ApiTestBase
{
    private const string Url = "api/v1/me/notifications";

    public NotificationTests(ErpSystemApi api) : base(api)
    {
    }

    #region Helpers
    // A company with one department, its owner, and Heba of HR. Every test has its own.
    private sealed record Place(HttpClient Heba, ApplicationUser HebaLogin, Department It, Dictionary<PositionLevel, int> Titles);

    private async Task<Place> NewPlaceAsync(params AppRole[] rolesOfHeba)
    {
        var code = Guid.NewGuid().ToString("N")[..12].ToUpper();
        var it = new Department { Company = new Company { Code = code, NameEn = "Company " + code }, Code = "IT", NameEn = "Technology" };
        var titles = Enum.GetValues<PositionLevel>().Select(level => new JobTitle { NameEn = $"{level} {code}", PositionLevel = level }).ToList();
        await using var context = Api.CreateContext();
        context.Add(it);
        context.AddRange(titles);
        await context.SaveChangesAsync();

        var login = await CreateLoginAsync(roles: rolesOfHeba.Length == 0 ? [AppRole.HrAdmin] : rolesOfHeba);
        var place = new Place(await SignInAsync(login), login, it, titles.ToDictionary(t => t.PositionLevel, t => t.JobTitleId));
        await AddAsync(place, PositionLevel.Owner, "Nabil");
        return place;
    }

    private static Task<HttpResponseMessage> PostAsync(Place place, PositionLevel level, string nameEn, int? managerEmployeeId = null)
    {
        return place.Heba.PostAsJsonAsync("api/v1/employees", new { nameEn, departmentId = place.It.DepartmentId, jobTitleId = place.Titles[level], managerEmployeeId });
    }

    private static async Task<EmployeeResponse> AddAsync(Place place, PositionLevel level, string nameEn, int? managerEmployeeId = null)
    {
        return (await ReadDataAsync<CreateEmployeeResponse>(await PostAsync(place, level, nameEn, managerEmployeeId), HttpStatusCode.Created)).Employee;
    }

    private async Task<HttpClient> SignInAsEmployeeAsync(EmployeeResponse employee, bool isActive = true)
    {
        var login = await LoginOfAsync(employee);
        if (!isActive)
            await using (var context = Api.CreateContext())
                await context.Employees.Where(e => e.EmployeeId == employee.EmployeeId).ExecuteUpdateAsync(update => update.SetProperty(e => e.IsActive, false));
        return await SignInAsync(login);
    }

    private async Task<ApplicationUser> LoginOfAsync(EmployeeResponse employee)
    {
        var login = await CreateLoginAsync(roles: AppRole.Employee);
        await using var context = Api.CreateContext();
        await context.Employees.Where(e => e.EmployeeId == employee.EmployeeId).ExecuteUpdateAsync(update => update.SetProperty(e => e.UserId, login.Id));
        return login;
    }

    private async Task<HttpClient> AdminAsync() => await SignInAsync(await CreateLoginAsync(roles: AppRole.SystemAdmin));

    private static async Task<List<NotificationResponse>> BellAsync(HttpClient device, string filter = "")
    {
        return (await ReadDataAsync<PagedResult<NotificationResponse>>(await device.GetAsync(Url + "?pageSize=100" + filter))).Items;
    }

    private static async Task<int> CountAsync(HttpClient device) => await ReadDataAsync<int>(await device.GetAsync(Url + "/unread-count"));
    #endregion

    #region Who is told
    [Fact]   // rows 1 and 2
    public async Task NewEmployee_Should_TellTheManagers_AndTheAdmins()
    {
        var place = await NewPlaceAsync();
        var manager = await SignInAsEmployeeAsync(await AddAsync(place, PositionLevel.Manager, "Tarek"));
        var supervisor = await SignInAsEmployeeAsync(await AddAsync(place, PositionLevel.Supervisor, "Mona"));
        await manager.PostAsync(Url + "/read-all", null);   // he was told about Mona
        var admin = await AdminAsync();

        var sara = await AddAsync(place, PositionLevel.Employee, "Sara");

        foreach (var device in new[] { manager, supervisor })
        {
            var message = Assert.Single(await BellAsync(device, "&unreadOnly=true"));
            Assert.Equal(("NEW_EMPLOYEE", "New employee in Technology", null), (message.Type, message.Title, message.PageKey));
            Assert.Contains($"Sara ({sara.EmployeeCode})", message.Body);
        }
        var toAdmin = Assert.Single(await BellAsync(admin));
        Assert.Equal(("NEEDS_LOGIN", "users", (long?)sara.EmployeeId), (toAdmin.Type, toAdmin.PageKey, toAdmin.RecordId));
    }

    [Fact]   // row 3
    public async Task NewLogin_Should_WelcomeSara_AtHerFirstSignIn()
    {
        var place = await NewPlaceAsync();
        var sara = await AddAsync(place, PositionLevel.Employee, "Sara");
        var userName = "u" + Guid.NewGuid().ToString("N")[..12];
        await ReadDataAsync<UserResponse>(await (await AdminAsync()).PostAsJsonAsync("api/v1/users", new { sara.EmployeeId, userName, password = Password }), HttpStatusCode.Created);

        var device = Api.CreateDevice();
        UseToken(device, await ReadLoginAsync(await LoginAsync(device, userName)));
        await ReadErrorAsync(await device.GetAsync(Url + "/unread-count"), HttpStatusCode.Forbidden);   // her own password first
        UseToken(device, await ReadLoginAsync(await ChangePasswordAsync(device, Password, "Blue7River")));

        var message = Assert.Single(await BellAsync(device));
        Assert.Equal(("WELCOME", "Welcome, Sara", "profile"), (message.Type, message.Title, message.PageKey));
    }

    [Fact]   // row 4
    public async Task NewEmployee_Should_NotTellThePersonWhoDidIt()
    {
        var place = await NewPlaceAsync(AppRole.HrAdmin, AppRole.SystemAdmin);   // an admin who also works for HR
        var other = await AdminAsync();

        await AddAsync(place, PositionLevel.Employee, "Sara");

        Assert.Empty(await BellAsync(place.Heba));
        Assert.Single(await BellAsync(other));
    }

    [Fact]   // row 5
    public async Task NewEmployee_Should_TellTheirOwnSupervisor_AlsoTheSecondOne()
    {
        var place = await NewPlaceAsync();
        await AddAsync(place, PositionLevel.Manager, "Tarek");
        await AddAsync(place, PositionLevel.Supervisor, "Mona");
        var second = await AddAsync(place, PositionLevel.Supervisor, "Karim");   // has no row in HR_DEPARTMENT_ROLE
        var karim = await SignInAsEmployeeAsync(second);

        await AddAsync(place, PositionLevel.Employee, "Sara", second.EmployeeId);

        Assert.Equal("NEW_EMPLOYEE", Assert.Single(await BellAsync(karim)).Type);
    }

    [Fact]   // row 6
    public async Task NewEmployee_Should_SkipPeopleWhoLeft_AndDisabledLogins()
    {
        var place = await NewPlaceAsync();
        var left = await SignInAsEmployeeAsync(await AddAsync(place, PositionLevel.Manager, "Tarek"), isActive: false);
        var disabledAdmin = await CreateLoginAsync(roles: AppRole.SystemAdmin);
        await SetLockoutEndAsync(disabledAdmin, DateTimeOffset.MaxValue);
        var lockedAdmin = await CreateLoginAsync(roles: AppRole.SystemAdmin);
        await SetLockoutEndAsync(lockedAdmin, DateTimeOffset.UtcNow.AddMinutes(5));   // only 5 wrong passwords

        await AddAsync(place, PositionLevel.Employee, "Sara");   // nobody of the department has a login that works: still saved

        Assert.Empty(await BellAsync(left));
        await using var context = Api.CreateContext();
        Assert.Equal(lockedAdmin.Id, (await context.UserNotifications.SingleAsync(n => n.UserId == disabledAdmin.Id || n.UserId == lockedAdmin.Id)).UserId);
    }

    [Fact]   // row 7
    public async Task RefusedEmployee_Should_TellNobody()
    {
        var place = await NewPlaceAsync();
        var admin = await AdminAsync();

        await ReadErrorAsync(await PostAsync(place, PositionLevel.Owner, "Second owner"), HttpStatusCode.Conflict);
        await ReadErrorAsync(await PostAsync(place, PositionLevel.Employee, "Sara", managerEmployeeId: 999999), HttpStatusCode.UnprocessableEntity);

        Assert.Equal(0, await CountAsync(admin));
    }
    #endregion

    #region The bell
    [Fact]   // rows 8 and 9
    public async Task Bell_Should_CountTheUnread_AndForgetThemWhenRead()
    {
        var place = await NewPlaceAsync();
        var admin = await AdminAsync();
        foreach (var name in new[] { "One", "Two", "Three" })
            await AddAsync(place, PositionLevel.Employee, name);

        var messages = await BellAsync(admin);
        Assert.Equal(["Three", "Two", "One"], messages.Select(m => m.Body!.Split(' ')[0]));   // the newest first
        Assert.Equal(3, await CountAsync(admin));

        for (var i = 0; i < 2; i++)   // a second click changes nothing
            Assert.Equal(HttpStatusCode.NoContent, (await admin.PostAsync($"{Url}/{messages[0].Id}/read", null)).StatusCode);
        Assert.Equal(2, await CountAsync(admin));
        Assert.DoesNotContain(await BellAsync(admin, "&unreadOnly=true"), m => m.Id == messages[0].Id);

        Assert.Equal(HttpStatusCode.NoContent, (await admin.PostAsync(Url + "/read-all", null)).StatusCode);
        Assert.Equal(0, await CountAsync(admin));
        Assert.All(await BellAsync(admin), m => Assert.NotNull(m.ReadAt));
    }

    [Fact]   // row 10
    public async Task Bell_Should_ShowAndChangeOnlyMyMessages()
    {
        var place = await NewPlaceAsync();
        var admin = await AdminAsync();
        await AddAsync(place, PositionLevel.Employee, "Sara");
        var message = Assert.Single(await BellAsync(admin));

        Assert.Empty(await BellAsync(place.Heba));
        await ReadErrorAsync(await place.Heba.PostAsync($"{Url}/{message.Id}/read", null), HttpStatusCode.NotFound);
        await place.Heba.PostAsync(Url + "/read-all", null);

        Assert.Equal(1, await CountAsync(admin));
        await ReadErrorAsync(await Api.CreateDevice().GetAsync(Url), HttpStatusCode.Unauthorized);
        await ReadErrorAsync(await admin.GetAsync(Url + "?pageSize=101"), HttpStatusCode.BadRequest);
    }

    [Fact]   // row 11
    public async Task Bell_Should_NotKeepTheSessionAlive()
    {
        var login = await CreateLoginAsync(roles: AppRole.SystemAdmin);
        var admin = await SignInAsync(login);
        await using var context = Api.CreateContext();
        var before = await context.RefreshTokens.AsNoTracking().SingleAsync(t => t.UserId == login.Id);

        for (var i = 0; i < 3; i++)
            await CountAsync(admin);

        var after = await context.RefreshTokens.AsNoTracking().SingleAsync(t => t.UserId == login.Id);   // Single = no new one
        Assert.Equal(before.ExpiresAt, after.ExpiresAt);
    }

    [Fact]   // row 12
    public async Task Times_Should_SayThatTheyAreUtc()
    {
        var place = await NewPlaceAsync();
        var admin = await AdminAsync();
        await AddAsync(place, PositionLevel.Employee, "Sara");
        await admin.PostAsync(Url + "/read-all", null);

        var text = await (await admin.GetAsync(Url)).Content.ReadAsStringAsync();

        Assert.Matches("\"createdAt\":\"[^\"]+Z\"", text);
        Assert.Matches("\"readAt\":\"[^\"]+Z\"", text);
        Assert.InRange(Assert.Single(await BellAsync(admin)).CreatedAt, DateTime.UtcNow.AddMinutes(-5), DateTime.UtcNow.AddMinutes(5));
    }
    #endregion
}
