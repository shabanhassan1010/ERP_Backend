#region
using System.Net;
using ErpSystem.Application.Features.Auth.Commands.Login;
using ErpSystem.Domain.Enums;
using ErpSystem.Domain.Identity;
using ErpSystem.IntegrationTests.Setup;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.JsonWebTokens;
#endregion

namespace ErpSystem.IntegrationTests.Auth;

// LG-02. The row numbers are those of the table in the user story.
[Collection(ApiCollection.Name)]
public class LoginTests : ApiTestBase
{
    public LoginTests(ErpSystemApi api) : base(api)
    {
    }

    private async Task AssertRefusedAsync(HttpResponseMessage response)
    {
        var error = await ReadErrorAsync(response, HttpStatusCode.Unauthorized);
        Assert.Equal(LoginCommandHandler.RefusedMessage, error.Message);
        Assert.False(response.Headers.Contains("Set-Cookie"));
    }

    [Fact]   // rows 1 and 8
    public async Task Login_Should_GiveATokenWithAllRoles_When_UserNameOrEmailIsRight()
    {
        var user = await CreateLoginAsync(roles: [AppRole.HrAdmin, AppRole.Employee]);

        foreach (var name in new[] { user.UserName!.ToUpper(), user.Email! })
        {
            var response = await LoginAsync(Api.CreateDevice(), name);

            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            var token = new JsonWebToken((await ReadLoginAsync(response)).AccessToken);
            Assert.Equal(user.Id.ToString(), token.Subject);
            Assert.Equal(["Employee", "HrAdmin"], token.Claims.Where(c => c.Type == "role").Select(c => c.Value).Order());
        }
    }

    [Fact]
    public async Task Login_Should_PutTheRefreshTokenInAClosedCookie_AndOnlyItsHashInTheDatabase()
    {
        var user = await CreateLoginAsync();

        var response = await LoginAsync(Api.CreateDevice(), user.UserName);

        var cookie = Assert.Single(response.Headers.GetValues("Set-Cookie")).ToLowerInvariant();
        Assert.All(["erp_refresh=", "httponly", "secure", "samesite=strict", "path=/api/v1/auth"], part => Assert.Contains(part, cookie));

        await using var context = Api.CreateContext();
        var row = await context.RefreshTokens.SingleAsync(t => t.UserId == user.Id);
        Assert.Equal(3, (row.ExpiresAt - row.SessionStartedAt).TotalHours, precision: 2);
        Assert.DoesNotContain(row.TokenHash.ToLowerInvariant(), cookie);
    }

    [Fact]   // rows 2 and 3
    public async Task Login_Should_GiveOneMessage_When_PasswordIsWrongOrLoginDoesNotExist()
    {
        var user = await CreateLoginAsync();

        await AssertRefusedAsync(await LoginAsync(Api.CreateDevice(), user.UserName, "Wrong1234"));
        await AssertRefusedAsync(await LoginAsync(Api.CreateDevice(), "nobody.here"));
    }

    [Fact]   // row 4
    public async Task Login_Should_NameTheField_When_ItIsEmpty()
    {
        var error = await ReadErrorAsync(await LoginAsync(Api.CreateDevice(), "", ""), HttpStatusCode.BadRequest);

        Assert.Equal(["password", "userNameOrEmail"], error.Errors!.Keys.Order());
    }

    [Fact]   // rows 5 and 6
    public async Task Login_Should_LockAfter5WrongTries_AndOpenAfterTheLock()
    {
        var user = await CreateLoginAsync();
        var device = Api.CreateDevice();
        for (var i = 0; i < 5; i++)
            await AssertRefusedAsync(await LoginAsync(device, user.UserName, "Wrong1234"));

        await AssertRefusedAsync(await LoginAsync(device, user.UserName));   // the correct password, but locked
        var minutes = ((await ReloadAsync(user)).LockoutEnd!.Value - DateTimeOffset.UtcNow).TotalMinutes;
        Assert.InRange(minutes, 4, 5.1);

        await SetLockoutEndAsync(user, DateTimeOffset.UtcNow.AddSeconds(-1));
        Assert.Equal(HttpStatusCode.OK, (await LoginAsync(device, user.UserName)).StatusCode);
    }

    [Fact]
    public async Task Login_Should_CountEveryTry_When_TheyComeTogether()
    {
        var user = await CreateLoginAsync();

        await Task.WhenAll(Enumerable.Range(0, 5).Select(_ => LoginAsync(Api.CreateDevice(), user.UserName, "Wrong1234")));

        Assert.True((await ReloadAsync(user)).LockoutEnd > DateTimeOffset.UtcNow);
    }

    [Fact]   // row 7
    public async Task Login_Should_StayDisabled_When_PeopleGoOnTrying()
    {
        var user = await CreateLoginAsync();
        var farFuture = new DateTimeOffset(9999, 1, 1, 0, 0, 0, TimeSpan.Zero);
        await SetLockoutEndAsync(user, farFuture);
        var device = Api.CreateDevice();

        for (var i = 0; i < 6; i++)
            await AssertRefusedAsync(await LoginAsync(device, user.UserName, "Wrong1234"));

        await AssertRefusedAsync(await LoginAsync(device, user.UserName));
        Assert.Equal(farFuture, (await ReloadAsync(user)).LockoutEnd);
    }

    [Fact]   // row 9
    public async Task Login_Should_Refuse_When_OneAddressTriesMoreThan40TimesAMinute()
    {
        var device = Api.CreateDevice();
        var statuses = new List<HttpStatusCode>();
        for (var i = 0; i < 81; i++)   // 81, not 41: if a new minute starts in the middle, one of the two minutes still has more than 40
            statuses.Add((await LoginAsync(device, "", "")).StatusCode);

        Assert.All(statuses.Take(40), status => Assert.Equal(HttpStatusCode.BadRequest, status));
        Assert.Contains(HttpStatusCode.TooManyRequests, statuses);
    }

    [Fact]
    public async Task Database_Should_RefuseTheSameEmailTwice()
    {
        var user = await CreateLoginAsync();

        await using var context = Api.CreateContext();
        context.Users.Add(new ApplicationUser { UserName = "copy", NormalizedUserName = "COPY" + user.Id, Email = user.Email, NormalizedEmail = user.Email!.ToUpperInvariant() });

        await Assert.ThrowsAsync<DbUpdateException>(() => context.SaveChangesAsync());
    }
}
