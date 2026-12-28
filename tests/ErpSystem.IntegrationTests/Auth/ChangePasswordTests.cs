#region
using System.Net;
using ErpSystem.Application.Common.Models;
using ErpSystem.Domain.Enums;
using ErpSystem.IntegrationTests.Setup;
using Microsoft.EntityFrameworkCore;
#endregion

namespace ErpSystem.IntegrationTests.Auth;

// LG-03. The row numbers are those of the table in the user story. Rows 1 and 2 are about the screen.
[Collection(ApiCollection.Name)]
public class ChangePasswordTests : ApiTestBase
{
    private const string NewPassword = "Blue7River";

    public ChangePasswordTests(ErpSystemApi api) : base(api)
    {
    }

    private static async Task<HttpStatusCode> OpenPageAsync(HttpClient device, string url = ProbeController.Any)
    {
        return (await device.GetAsync(url)).StatusCode;
    }

    [Fact]   // row 3
    public async Task AnyOtherEndpoint_Should_Refuse_When_FirstPasswordIsNotChanged()
    {
        // SystemAdmin too: the strongest role does not pass before the password is changed.
        var device = await SignInAsync(await CreateLoginAsync(mustChangePassword: true, AppRole.SystemAdmin));

        foreach (var url in new[] { ProbeController.Any, ProbeController.AdminOnly })
        {
            var error = await ReadErrorAsync(await device.GetAsync(url), HttpStatusCode.Forbidden);
            Assert.Equal(ErrorCodes.PasswordChangeRequired, error.Code);
        }
        Assert.Equal(HttpStatusCode.OK, await OpenPageAsync(device, "health"));
    }

    [Fact]   // rows 6 and 7
    public async Task ChangePassword_Should_OpenThePagesAndStopTheOldPassword()
    {
        var user = await CreateLoginAsync(mustChangePassword: true);
        var device = await SignInAsync(user);

        var response = await ChangePasswordAsync(device, Password, NewPassword);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var login = await ReadLoginAsync(response);
        Assert.False(login.MustChangePassword);
        UseToken(device, login);
        Assert.Equal(HttpStatusCode.OK, await OpenPageAsync(device));   // continues without a new sign-in

        Assert.Equal(HttpStatusCode.Unauthorized, (await LoginAsync(Api.CreateDevice(), user.UserName)).StatusCode);
        var nextDay = await LoginAsync(Api.CreateDevice(), user.UserName, NewPassword);
        Assert.False((await ReadLoginAsync(nextDay)).MustChangePassword);
    }

    [Fact]   // decided 2026-12-28: at once, not after 15 minutes
    public async Task ChangePassword_Should_SignOutTheOtherDeviceAtOnce()
    {
        var user = await CreateLoginAsync();
        var phone = await SignInAsync(user);
        var pc = await SignInAsync(user);
        Assert.Equal(HttpStatusCode.OK, await OpenPageAsync(phone));

        await ChangePasswordAsync(pc, Password, NewPassword);

        await ReadErrorAsync(await phone.GetAsync(ProbeController.Any), HttpStatusCode.Unauthorized);
        await using var context = Api.CreateContext();
        var rows = await context.RefreshTokens.Where(t => t.UserId == user.Id).OrderBy(t => t.Id).Select(t => t.IsRevoked).ToListAsync();
        Assert.Equal([true, true, false], rows);   // phone, pc before, pc now
    }

    [Fact]   // row 4
    public async Task ChangePassword_Should_ChangeNothing_When_CurrentPasswordIsWrong()
    {
        var user = await CreateLoginAsync(mustChangePassword: true);
        var before = await ReloadAsync(user);
        var device = await SignInAsync(user);

        await ReadErrorAsync(await ChangePasswordAsync(device, "Wrong1234", NewPassword), HttpStatusCode.UnprocessableEntity);

        var after = await ReloadAsync(user);
        Assert.Equal(before.PasswordHash, after.PasswordHash);
        Assert.True(after.MustChangePassword);
        Assert.Equal(1, after.AccessFailedCount);
    }

    [Theory]   // row 5
    [InlineData(Password)]        // the current one
    [InlineData("Blue7")]
    [InlineData("blue7river")]
    [InlineData("BlueRiver")]
    [InlineData("Password1")]
    public async Task ChangePassword_Should_NameTheRule_When_NewPasswordIsNotGood(string newPassword)
    {
        var user = await CreateLoginAsync(mustChangePassword: true);
        var device = await SignInAsync(user);

        var error = await ReadErrorAsync(await ChangePasswordAsync(device, Password, newPassword), HttpStatusCode.BadRequest);

        Assert.Single(error.Errors!["newPassword"]);
        Assert.True((await ReloadAsync(user)).MustChangePassword);
        Assert.Equal(HttpStatusCode.OK, (await ChangePasswordAsync(device, Password, NewPassword)).StatusCode);   // the session still works
    }

    [Fact]
    public async Task ChangePassword_Should_LockAndSignOutEverywhere_After5WrongTries()
    {
        var user = await CreateLoginAsync();
        var phone = await SignInAsync(user);
        var openPc = await SignInAsync(user);

        for (var i = 0; i < 4; i++)
            await ReadErrorAsync(await ChangePasswordAsync(openPc, "Wrong1234", NewPassword), HttpStatusCode.UnprocessableEntity);
        await ReadErrorAsync(await ChangePasswordAsync(openPc, "Wrong1234", NewPassword), HttpStatusCode.Unauthorized);

        Assert.Equal(HttpStatusCode.Unauthorized, await OpenPageAsync(openPc));
        Assert.Equal(HttpStatusCode.Unauthorized, await OpenPageAsync(phone));
        Assert.Equal(HttpStatusCode.Unauthorized, (await LoginAsync(Api.CreateDevice(), user.UserName)).StatusCode);   // locked
        await using var context = Api.CreateContext();
        Assert.False(await context.RefreshTokens.AnyAsync(t => t.UserId == user.Id && !t.IsRevoked));
    }

    [Fact]
    public async Task OpenSession_Should_GoOnButNotChangeThePassword_When_SomebodyElseLocksTheLogin()
    {
        var user = await CreateLoginAsync();
        var device = await SignInAsync(user);
        await SetLockoutEndAsync(user, DateTimeOffset.UtcNow.AddMinutes(5));

        Assert.Equal(HttpStatusCode.OK, await OpenPageAsync(device));
        await ReadErrorAsync(await ChangePasswordAsync(device, Password, NewPassword), HttpStatusCode.UnprocessableEntity);
    }

    [Fact]
    public async Task Endpoints_Should_BeClosed_When_ThereIsNoTokenOrItWasChanged()
    {
        var stranger = Api.CreateDevice();
        await ReadErrorAsync(await stranger.GetAsync(ProbeController.Any), HttpStatusCode.Unauthorized);
        await ReadErrorAsync(await ChangePasswordAsync(stranger, Password, NewPassword), HttpStatusCode.Unauthorized);

        // The token of a regular employee, with one letter of the signature replaced.
        var device = await SignInAsync(await CreateLoginAsync(roles: AppRole.Employee));
        await ReadErrorAsync(await device.GetAsync(ProbeController.AdminOnly), HttpStatusCode.Forbidden);
        var token = device.DefaultRequestHeaders.Authorization!.Parameter!;
        var middle = token.LastIndexOf('.') + 10;
        var changed = token[..middle] + (token[middle] == 'A' ? 'B' : 'A') + token[(middle + 1)..];
        device.DefaultRequestHeaders.Authorization = new("Bearer", changed);
        Assert.Equal(HttpStatusCode.Unauthorized, await OpenPageAsync(device));
    }
}
