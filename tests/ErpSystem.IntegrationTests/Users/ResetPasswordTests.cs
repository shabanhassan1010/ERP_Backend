#region
using System.Net;
using System.Net.Http.Json;
using ErpSystem.Application.Common.Models;
using ErpSystem.Application.Features.Users.DTOs;
using ErpSystem.Domain.Enums;
using ErpSystem.Domain.Identity;
using ErpSystem.IntegrationTests.Setup;
#endregion

namespace ErpSystem.IntegrationTests.Users;

// LG-09. The row numbers are those of the table in 01-Login.md.
[Collection(ApiCollection.Name)]
public class ResetPasswordTests : ApiTestBase
{
    private const string NewPassword = "Blue7River";

    public ResetPasswordTests(ErpSystemApi api) : base(api)
    {
    }

    #region Helpers
    private async Task<HttpClient> AdminAsync() => await SignInAsync(await CreateLoginAsync(roles: AppRole.SystemAdmin));

    private static Task<HttpResponseMessage> ResetAsync(HttpClient device, ApplicationUser user, string? password = NewPassword)
    {
        return device.PostAsJsonAsync($"api/v1/users/{user.Id}/reset-password", new { password });
    }

    private async Task<HttpStatusCode> TryLoginAsync(ApplicationUser user, string password)
    {
        return (await LoginAsync(Api.CreateDevice(), user.UserName, password)).StatusCode;
    }
    #endregion

    [Fact]   // row 1
    public async Task Reset_Should_StopTheOldPassword_AndAskForAnOwnOne()
    {
        var nada = await CreateLoginAsync(roles: AppRole.Employee);

        var user = await ReadDataAsync<UserResponse>(await ResetAsync(await AdminAsync(), nada));

        Assert.True(user.MustChangePassword);
        Assert.Equal(HttpStatusCode.Unauthorized, await TryLoginAsync(nada, Password));

        var device = await SignInAsync(nada, NewPassword);
        Assert.Equal(ErrorCodes.PasswordChangeRequired, (await ReadErrorAsync(await device.GetAsync(ProbeController.Any), HttpStatusCode.Forbidden)).Code);
        UseToken(device, await ReadLoginAsync(await ChangePasswordAsync(device, NewPassword, "Green8Field")));
        Assert.Equal(HttpStatusCode.OK, (await device.GetAsync(ProbeController.Any)).StatusCode);
    }

    [Fact]   // row 2
    public async Task Reset_Should_EndEveryOpenSession()
    {
        var nada = await CreateLoginAsync(roles: AppRole.Employee);
        var pc = await SignInAsync(nada);
        var phone = await SignInAsync(nada);

        await ReadDataAsync<UserResponse>(await ResetAsync(await AdminAsync(), nada));

        foreach (var device in new[] { pc, phone })
        {
            Assert.Equal(HttpStatusCode.Unauthorized, (await device.GetAsync(ProbeController.Any)).StatusCode);
            Assert.Equal(HttpStatusCode.Unauthorized, (await device.PostAsync("api/v1/auth/refresh", null)).StatusCode);   // so the screen opens the sign-in page
        }
    }

    [Fact]   // row 3
    public async Task Reset_Should_OpenTheLock_Of5WrongPasswords()
    {
        var nada = await CreateLoginAsync(roles: AppRole.Employee);
        for (var i = 0; i < 5; i++)
            await TryLoginAsync(nada, "Wrong2026X");
        Assert.Equal(HttpStatusCode.Unauthorized, await TryLoginAsync(nada, Password));

        var user = await ReadDataAsync<UserResponse>(await ResetAsync(await AdminAsync(), nada));

        Assert.Equal(LoginStatus.Active, user.Status);
        Assert.Equal(HttpStatusCode.OK, await TryLoginAsync(nada, NewPassword));
    }

    [Fact]   // row 4
    public async Task Reset_Should_KeepADisabledLoginDisabled()
    {
        var nada = await CreateLoginAsync(roles: AppRole.Employee);
        await SetLockoutEndAsync(nada, DateTimeOffset.MaxValue);

        var user = await ReadDataAsync<UserResponse>(await ResetAsync(await AdminAsync(), nada));

        Assert.Equal(LoginStatus.Disabled, user.Status);
        Assert.Equal(HttpStatusCode.Unauthorized, await TryLoginAsync(nada, NewPassword));
    }

    [Fact]   // row 5
    public async Task Reset_Should_RefuseTheAdminThemselves()
    {
        var login = await CreateLoginAsync(roles: AppRole.SystemAdmin);
        var admin = await SignInAsync(login);

        await ReadErrorAsync(await ResetAsync(admin, login), HttpStatusCode.UnprocessableEntity);

        Assert.Equal(HttpStatusCode.OK, await TryLoginAsync(login, Password));
    }

    [Fact]   // row 6
    public async Task Reset_Should_ChangeNothing_When_ThePasswordIsWeak()
    {
        var admin = await AdminAsync();
        var nada = await CreateLoginAsync(roles: AppRole.Employee);
        var device = await SignInAsync(nada);

        foreach (var password in new[] { null, "", "short1A", "nocapital1", "NoNumberHere", "Password1", nada.UserName!.ToUpper() + "1" })
            Assert.Equal(["password"], (await ReadErrorAsync(await ResetAsync(admin, nada, password), HttpStatusCode.BadRequest)).Errors!.Keys);

        Assert.Equal(HttpStatusCode.OK, (await device.GetAsync(ProbeController.Any)).StatusCode);   // she is still signed in
        Assert.Equal(HttpStatusCode.OK, await TryLoginAsync(nada, Password));
        Assert.False((await ReloadAsync(nada)).MustChangePassword);
    }

    [Fact]   // row 7
    public async Task Reset_Should_BeForTheSystemAdminOnly()
    {
        var nada = await CreateLoginAsync(roles: AppRole.Employee);

        foreach (var role in new[] { AppRole.HrAdmin, AppRole.Employee })
            await ReadErrorAsync(await ResetAsync(await SignInAsync(await CreateLoginAsync(roles: role)), nada), HttpStatusCode.Forbidden);
        await ReadErrorAsync(await ResetAsync(await AdminAsync(), new ApplicationUser { Id = Guid.NewGuid() }), HttpStatusCode.NotFound);

        Assert.Equal(HttpStatusCode.OK, await TryLoginAsync(nada, Password));
    }
}
