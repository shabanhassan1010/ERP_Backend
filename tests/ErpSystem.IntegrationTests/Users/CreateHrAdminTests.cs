#region
using System.Net;
using System.Net.Http.Json;
using ErpSystem.Application.Features.Users.DTOs;
using ErpSystem.Domain.Enums;
using ErpSystem.IntegrationTests.Setup;
using Microsoft.EntityFrameworkCore;
#endregion

namespace ErpSystem.IntegrationTests.Users;

// The login of the first HR person, without an employee record (L-4).
[Collection(ApiCollection.Name)]
public class CreateHrAdminTests : ApiTestBase
{
    private const string Url = "api/v1/users/hr-admin";

    public CreateHrAdminTests(ErpSystemApi api) : base(api)
    {
    }

    private async Task<HttpClient> AdminAsync() => await SignInAsync(await CreateLoginAsync(roles: AppRole.SystemAdmin));
    private static string NewName() => "hr" + Guid.NewGuid().ToString("N")[..12];

    [Fact]
    public async Task Create_Should_MakeALoginThatChangesItsPasswordFirst_ThenOpensHrPages()
    {
        var name = NewName();

        var user = await ReadDataAsync<UserResponse>(
            await (await AdminAsync()).PostAsJsonAsync(Url, new { userName = name, email = name + "@example.com", password = Password }), HttpStatusCode.Created);

        Assert.Equal(["HrAdmin"], user.Roles);
        var device = Api.CreateDevice();
        var login = await ReadLoginAsync(await LoginAsync(device, name + "@example.com"));
        Assert.True(login.MustChangePassword);
        UseToken(device, login);
        Assert.Equal(HttpStatusCode.Forbidden, (await device.GetAsync("api/v1/companies")).StatusCode);
        UseToken(device, await ReadLoginAsync(await ChangePasswordAsync(device, Password, "Blue7River")));
        Assert.Equal(HttpStatusCode.OK, (await device.GetAsync("api/v1/companies")).StatusCode);
    }

    [Fact]
    public async Task Create_Should_Refuse_When_UserNameOrEmailIsTaken()
    {
        var existing = await CreateLoginAsync();
        var admin = await AdminAsync();

        await ReadErrorAsync(await admin.PostAsJsonAsync(Url, new { userName = existing.UserName!.ToUpper(), password = Password }), HttpStatusCode.Conflict);
        await ReadErrorAsync(await admin.PostAsJsonAsync(Url, new { userName = NewName(), email = existing.Email!.ToUpper(), password = Password }), HttpStatusCode.Conflict);
    }

    [Fact]
    public async Task Create_Should_LetOnlyOnePass_When_TwoAdminsUseTheSameEmailTogether()
    {
        var admin = await AdminAsync();
        var email = NewName() + "@example.com";

        var answers = await Task.WhenAll(Enumerable.Range(0, 4).Select(_ => admin.PostAsJsonAsync(Url, new { userName = NewName(), email, password = Password })));

        Assert.Single(answers, a => a.StatusCode == HttpStatusCode.Created);
        Assert.Equal(3, answers.Count(a => a.StatusCode == HttpStatusCode.Conflict));
    }

    [Theory]
    [InlineData("ab", null, Password, "userName")]
    [InlineData("heba ali", null, Password, "userName")]
    [InlineData("heba@home", null, Password, "userName")]
    [InlineData("heba.ok", "not-an-email", Password, "email")]
    [InlineData("heba.ok", null, "", "password")]
    [InlineData("heba.ok", null, "Password1", "password")]   // too common
    public async Task Create_Should_NameTheField_AndSaveNothing_When_ItIsWrong(string userName, string? email, string password, string field)
    {
        var error = await ReadErrorAsync(await (await AdminAsync()).PostAsJsonAsync(Url, new { userName, email, password }), HttpStatusCode.BadRequest);

        Assert.Equal([field], error.Errors!.Keys);
        await using var context = Api.CreateContext();
        Assert.False(await context.Users.AnyAsync(u => u.UserName == userName));
    }

    [Fact]
    public async Task Create_Should_BeForSystemAdminOnly()
    {
        var hr = await SignInAsync(await CreateLoginAsync(roles: AppRole.HrAdmin));

        await ReadErrorAsync(await hr.PostAsJsonAsync(Url, new { userName = NewName(), password = Password }), HttpStatusCode.Forbidden);
    }
}
