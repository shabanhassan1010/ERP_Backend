#region
using System.Net;
using ErpSystem.Application.Features.Users.DTOs;
using ErpSystem.Domain.Enums;
using ErpSystem.Domain.Identity;
using ErpSystem.IntegrationTests.Setup;
using Microsoft.EntityFrameworkCore;
#endregion

namespace ErpSystem.IntegrationTests.Users;

// LG-10. The row numbers are those of the table in 01-Login.md.
[Collection(ApiCollection.Name)]
public class DisableUserTests : ApiTestBase
{
    public DisableUserTests(ErpSystemApi api) : base(api)
    {
    }

    #region Helpers
    private async Task<HttpClient> AdminAsync() => await SignInAsync(await CreateLoginAsync(roles: AppRole.SystemAdmin));

    private static Task<HttpResponseMessage> DisableAsync(HttpClient device, ApplicationUser user) => device.PostAsync($"api/v1/users/{user.Id}/disable", null);
    private static Task<HttpResponseMessage> EnableAsync(HttpClient device, ApplicationUser user) => device.PostAsync($"api/v1/users/{user.Id}/enable", null);

    private async Task<HttpStatusCode> TryLoginAsync(ApplicationUser user, string password = Password)
    {
        return (await LoginAsync(Api.CreateDevice(), user.UserName, password)).StatusCode;
    }

    private static async Task<HttpStatusCode> OpenPageAsync(HttpClient device) => (await device.GetAsync(ProbeController.Any)).StatusCode;
    #endregion

    [Fact]   // row 1
    public async Task Disable_Should_SignNadaOutAtOnce_AndRefuseHerSignIn()
    {
        var nada = await CreateLoginAsync(roles: AppRole.Employee);
        var pc = await SignInAsync(nada);
        var phone = await SignInAsync(nada);

        var user = await ReadDataAsync<UserResponse>(await DisableAsync(await AdminAsync(), nada));

        Assert.Equal(LoginStatus.Disabled, user.Status);
        foreach (var device in new[] { pc, phone })
        {
            Assert.Equal(HttpStatusCode.Unauthorized, await OpenPageAsync(device));
            Assert.Equal(HttpStatusCode.Unauthorized, (await device.PostAsync("api/v1/auth/refresh", null)).StatusCode);
        }
        Assert.Equal(HttpStatusCode.Unauthorized, await TryLoginAsync(nada));
    }

    [Fact]   // rows 2 and 5
    public async Task Enable_Should_LetHerIn_WithTheSamePasswordAndRoles_AndHerRecordStays()
    {
        var admin = await AdminAsync();
        var nada = await CreateLoginAsync(roles: [AppRole.Employee, AppRole.HrAdmin]);
        var employee = await CreateEmployeeAsync(nada, "Nada");
        var oldDevice = await SignInAsync(nada);
        await ReadDataAsync<UserResponse>(await DisableAsync(admin, nada));

        var user = await ReadDataAsync<UserResponse>(await EnableAsync(admin, nada));

        Assert.Equal((LoginStatus.Active, false, employee.EmployeeId), (user.Status, user.MustChangePassword, user.EmployeeId));
        Assert.Equal(["Employee", "HrAdmin"], user.Roles);
        Assert.Equal(HttpStatusCode.OK, await OpenPageAsync(await SignInAsync(nada)));

        // The session from before does not come back.
        Assert.Equal(HttpStatusCode.Unauthorized, await OpenPageAsync(oldDevice));
        Assert.Equal(HttpStatusCode.Unauthorized, (await oldDevice.PostAsync("api/v1/auth/refresh", null)).StatusCode);
    }

    [Fact]   // row 3
    public async Task Enable_Should_Refuse_When_TheEmployeeLeft()
    {
        var admin = await AdminAsync();
        var nada = await CreateLoginAsync(roles: AppRole.Employee);
        var employee = await CreateEmployeeAsync(nada, "Nada");
        await ReadDataAsync<UserResponse>(await DisableAsync(admin, nada));
        await using (var context = Api.CreateContext())
            await context.Employees.Where(e => e.EmployeeId == employee.EmployeeId).ExecuteUpdateAsync(update => update.SetProperty(e => e.IsActive, false));

        await ReadErrorAsync(await EnableAsync(admin, nada), HttpStatusCode.UnprocessableEntity);

        Assert.Equal(HttpStatusCode.Unauthorized, await TryLoginAsync(nada));
    }

    [Fact]   // row 4
    public async Task Disable_Should_RefuseTheAdminThemselves()
    {
        var login = await CreateLoginAsync(roles: AppRole.SystemAdmin);
        var admin = await SignInAsync(login);

        await ReadErrorAsync(await DisableAsync(admin, login), HttpStatusCode.UnprocessableEntity);

        Assert.Equal(HttpStatusCode.OK, await OpenPageAsync(admin));
    }

    [Fact]   // row 6
    public async Task Enable_Should_OpenTheLock_Of5WrongPasswords()
    {
        var nada = await CreateLoginAsync(roles: AppRole.Employee);
        for (var i = 0; i < 5; i++)
            await TryLoginAsync(nada, "Wrong2026X");
        Assert.Equal(HttpStatusCode.Unauthorized, await TryLoginAsync(nada));

        await ReadDataAsync<UserResponse>(await EnableAsync(await AdminAsync(), nada));

        Assert.Equal(HttpStatusCode.OK, await TryLoginAsync(nada));
    }

    [Fact]   // row 7
    public async Task DisableAndEnable_Should_ChangeNothing_TheSecondTime()
    {
        var admin = await AdminAsync();
        var nada = await CreateLoginAsync(roles: AppRole.Employee);

        for (var i = 0; i < 2; i++)
            Assert.Equal(LoginStatus.Disabled, (await ReadDataAsync<UserResponse>(await DisableAsync(admin, nada))).Status);
        await ReadDataAsync<UserResponse>(await EnableAsync(admin, nada));
        var device = await SignInAsync(nada);

        Assert.Equal(LoginStatus.Active, (await ReadDataAsync<UserResponse>(await EnableAsync(admin, nada))).Status);
        Assert.Equal(HttpStatusCode.OK, await OpenPageAsync(device));
    }

    [Fact]   // row 8
    public async Task Disable_Should_BeForTheSystemAdminOnly()
    {
        var nada = await CreateLoginAsync(roles: AppRole.Employee);

        foreach (var role in new[] { AppRole.HrAdmin, AppRole.Employee })
        {
            var device = await SignInAsync(await CreateLoginAsync(roles: role));
            await ReadErrorAsync(await DisableAsync(device, nada), HttpStatusCode.Forbidden);
            await ReadErrorAsync(await EnableAsync(device, nada), HttpStatusCode.Forbidden);
        }
        var nobody = new ApplicationUser { Id = Guid.NewGuid() };
        await ReadErrorAsync(await DisableAsync(await AdminAsync(), nobody), HttpStatusCode.NotFound);
        await ReadErrorAsync(await EnableAsync(await AdminAsync(), nobody), HttpStatusCode.NotFound);

        Assert.Equal(HttpStatusCode.OK, await TryLoginAsync(nada));
    }

    [Fact]   // the check in TokenAuthentication: the stamp in this token is still the right one
    public async Task Token_Should_Stop_When_ItWasMadeAtTheMomentOfDisabling()
    {
        var nada = await CreateLoginAsync(roles: AppRole.Employee);
        var device = await SignInAsync(nada);

        await SetLockoutEndAsync(nada, DateTimeOffset.UtcNow.AddMinutes(5));
        Assert.Equal(HttpStatusCode.OK, await OpenPageAsync(device));             // 5 wrong passwords by somebody else don't stop her work
        await SetLockoutEndAsync(nada, DateTimeOffset.MaxValue);
        Assert.Equal(HttpStatusCode.Unauthorized, await OpenPageAsync(device));
    }

    [Fact]   // row 9
    public async Task TwoAdmins_Should_NotDisableEachOther_AtTheSameMoment()
    {
        for (var round = 0; round < 5; round++)
        {
            var one = await CreateLoginAsync(roles: AppRole.SystemAdmin);
            var two = await CreateLoginAsync(roles: AppRole.SystemAdmin);
            var deviceOne = await SignInAsync(one);
            var deviceTwo = await SignInAsync(two);

            await WithOnlyTheseAdminsAsync([one, two], async () =>
            {
                var answers = await Task.WhenAll(DisableAsync(deviceOne, two), DisableAsync(deviceTwo, one));

                Assert.Single(answers, a => a.StatusCode == HttpStatusCode.OK);
                Assert.Single(new[] { await TryLoginAsync(one), await TryLoginAsync(two) }, status => status == HttpStatusCode.OK);
            });
        }
    }
}
