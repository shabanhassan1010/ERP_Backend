#region
using System.Net;
using ErpSystem.API.Services;
using ErpSystem.Domain.Enums;
using ErpSystem.Domain.Identity;
using ErpSystem.IntegrationTests.Setup;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
#endregion

namespace ErpSystem.IntegrationTests.Auth;

// LG-04. The row numbers are those of the table in the user story.
[Collection(ApiCollection.Name)]
public class SessionTests : ApiTestBase
{
    private const string RefreshUrl = "api/v1/auth/refresh";
    private const string LogoutUrl = "api/v1/auth/logout";

    public SessionTests(ErpSystemApi api) : base(api)
    {
    }

    #region Helpers
    // A device keeps its cookie by itself, like a browser. These two are for a test that sends an old cookie, like a thief.
    private static string ReadCookie(HttpResponseMessage response)
    {
        return Assert.Single(response.Headers.GetValues("Set-Cookie")).Split(';')[0];   // erp_refresh=...
    }

    private async Task<HttpResponseMessage> SendCookieAsync(string cookie, string url = RefreshUrl)
    {
        var request = new HttpRequestMessage(HttpMethod.Post, url);
        request.Headers.Add("Cookie", cookie);
        return await Api.CreateDevice().SendAsync(request);
    }

    private static Task<HttpResponseMessage> RefreshAsync(HttpClient device) => device.PostAsync(RefreshUrl, null);

    private async Task<List<RefreshToken>> ReadRowsAsync(ApplicationUser user)
    {
        await using var context = Api.CreateContext();
        return await context.RefreshTokens.AsNoTracking().Where(t => t.UserId == user.Id).OrderBy(t => t.Id).ToListAsync();
    }

    // Instead of waiting: every time in the rows of this login is moved to the past.
    private async Task PassTimeAsync(ApplicationUser user, TimeSpan time)
    {
        await using var context = Api.CreateContext();
        foreach (var row in await context.RefreshTokens.Where(t => t.UserId == user.Id).ToListAsync())
        {
            row.CreatedAt -= time;
            row.ExpiresAt -= time;
            row.SessionStartedAt -= time;
        }
        await context.SaveChangesAsync();
    }
    #endregion

    [Fact]   // rows 1 and 2
    public async Task Refresh_Should_GiveNewTokens_AndKeepTheStartOfTheSession()
    {
        var user = await CreateLoginAsync(roles: AppRole.Employee);
        var device = await SignInAsync(user);
        await PassTimeAsync(user, TimeSpan.FromHours(2));

        var response = await RefreshAsync(device);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        UseToken(device, await ReadLoginAsync(response));
        Assert.Equal(HttpStatusCode.OK, (await device.GetAsync(ProbeController.Any)).StatusCode);

        var rows = await ReadRowsAsync(user);
        Assert.Equal([true, false], rows.Select(r => r.IsRevoked));
        Assert.Equal(rows[1].TokenHash, rows[0].ReplacedByTokenHash);
        Assert.Equal(rows[0].SessionStartedAt, rows[1].SessionStartedAt);
        Assert.Equal(3, (rows[1].ExpiresAt - DateTime.UtcNow).TotalHours, tolerance: 0.05);   // 3 more hours
        Assert.DoesNotContain(rows[1].TokenHash, ReadCookie(response), StringComparison.OrdinalIgnoreCase);

        Assert.Equal(HttpStatusCode.OK, (await RefreshAsync(device)).StatusCode);   // the new cookie works too
    }

    [Fact]   // row 3
    public async Task Refresh_Should_EndAllSessions_When_AUsedTokenComesBackAfterAMinute()
    {
        var user = await CreateLoginAsync();
        var phone = await SignInAsync(user);
        var stolenCookie = ReadCookie(await LoginAsync(Api.CreateDevice(), user.UserName));
        await SendCookieAsync(stolenCookie);   // used once
        await PassTimeAsync(user, TimeSpan.FromMinutes(1));

        await ReadErrorAsync(await SendCookieAsync(stolenCookie), HttpStatusCode.Unauthorized);

        Assert.All(await ReadRowsAsync(user), row => Assert.True(row.IsRevoked));
        Assert.Equal(HttpStatusCode.Unauthorized, (await phone.GetAsync(ProbeController.Any)).StatusCode);   // at once
        Assert.Equal(HttpStatusCode.Unauthorized, (await RefreshAsync(phone)).StatusCode);
    }

    [Fact]   // decided 2026-12-28: two tabs within 30 seconds are not a theft
    public async Task Refresh_Should_KeepTheSession_When_TwoTabsSendTheSameToken()
    {
        var user = await CreateLoginAsync();
        var cookie = ReadCookie(await LoginAsync(Api.CreateDevice(), user.UserName));

        var answers = await Task.WhenAll(Enumerable.Range(0, 5).Select(_ => SendCookieAsync(cookie)));   // five, to make it harder

        var winner = Assert.Single(answers, a => a.StatusCode == HttpStatusCode.OK);
        Assert.All(answers.Where(a => a != winner), a =>
        {
            Assert.Equal(HttpStatusCode.Unauthorized, a.StatusCode);
            Assert.False(a.Headers.Contains("Set-Cookie"));   // the new cookie of the first tab stays
        });
        Assert.Equal([true, false], (await ReadRowsAsync(user)).Select(r => r.IsRevoked));          // one new token, not five
        Assert.Equal(HttpStatusCode.OK, (await SendCookieAsync(ReadCookie(winner))).StatusCode);    // the second try of the other tab
    }

    [Fact]   // rows 4 and 5
    public async Task Logout_Should_EndThisDeviceOnly()
    {
        var user = await CreateLoginAsync();
        var phone = await SignInAsync(user);
        var pc = Api.CreateDevice();
        var oldCookie = ReadCookie(await LoginAsync(pc, user.UserName));

        var response = await pc.PostAsync(LogoutUrl, null);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Equal("erp_refresh=", ReadCookie(response));   // the browser deletes it
        await ReadErrorAsync(await RefreshAsync(pc), HttpStatusCode.Unauthorized);
        await PassTimeAsync(user, TimeSpan.FromMinutes(1));
        await ReadErrorAsync(await SendCookieAsync(oldCookie), HttpStatusCode.Unauthorized);
        Assert.Equal(HttpStatusCode.OK, (await RefreshAsync(phone)).StatusCode);
    }

    [Fact]
    public async Task Logout_Should_EndTheSession_When_AnotherTabHasJustRefreshed()
    {
        var user = await CreateLoginAsync();
        var firstCookie = ReadCookie(await LoginAsync(Api.CreateDevice(), user.UserName));
        await SendCookieAsync(firstCookie);

        await SendCookieAsync(firstCookie, LogoutUrl);

        Assert.All(await ReadRowsAsync(user), row => Assert.True(row.IsRevoked));
    }

    [Fact]
    public async Task Logout_Should_Work_When_ThereIsNoSession()
    {
        Assert.Equal(HttpStatusCode.NoContent, (await Api.CreateDevice().PostAsync(LogoutUrl, null)).StatusCode);
    }

    [Fact]   // row 6
    public async Task Refresh_Should_Refuse_After3HoursWithoutUse()
    {
        var user = await CreateLoginAsync();
        var device = await SignInAsync(user);
        await PassTimeAsync(user, TimeSpan.FromHours(3));

        await ReadErrorAsync(await RefreshAsync(device), HttpStatusCode.Unauthorized);
    }

    [Fact]   // row 7
    public async Task Refresh_Should_Refuse_After12Hours_EvenWhileWorking()
    {
        var user = await CreateLoginAsync();
        var device = await SignInAsync(user);
        for (var i = 0; i < 5; i++)
        {
            await PassTimeAsync(user, TimeSpan.FromHours(2));
            Assert.Equal(HttpStatusCode.OK, (await RefreshAsync(device)).StatusCode);
        }

        // 10 hours have passed. The last token lives 2 hours, not 3.
        Assert.Equal(2, ((await ReadRowsAsync(user)).Last().ExpiresAt - DateTime.UtcNow).TotalHours, tolerance: 0.05);
        await PassTimeAsync(user, TimeSpan.FromHours(2));
        await ReadErrorAsync(await RefreshAsync(device), HttpStatusCode.Unauthorized);
    }

    [Fact]   // the other device still has its old cookie. It must not look like a theft and end the new session
    public async Task Refresh_Should_NotEndTheNewSession_When_TheOtherDeviceComesAfterANewPassword()
    {
        var user = await CreateLoginAsync();
        var phone = await SignInAsync(user);
        var pc = await SignInAsync(user);
        await ChangePasswordAsync(pc, Password, "Blue7River");
        await PassTimeAsync(user, TimeSpan.FromMinutes(1));

        Assert.Equal(HttpStatusCode.Unauthorized, (await RefreshAsync(phone)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await RefreshAsync(pc)).StatusCode);
    }

    [Fact]
    public async Task Cleanup_Should_DeleteOnlySessionsOlderThan7Days()
    {
        var old = await CreateLoginAsync();
        await SignInAsync(old);
        await PassTimeAsync(old, TimeSpan.FromDays(7.1));
        var recent = await CreateLoginAsync();
        await SignInAsync(recent);
        await PassTimeAsync(recent, TimeSpan.FromDays(6.9));

        // The service itself runs once a day. Here we ask it to do its work now.
        var cleanup = Api.Services.GetServices<IHostedService>().OfType<RefreshTokenCleanupService>().Single();
        await cleanup.CleanAsync(CancellationToken.None);

        Assert.Empty(await ReadRowsAsync(old));
        Assert.Single(await ReadRowsAsync(recent));
    }
}
