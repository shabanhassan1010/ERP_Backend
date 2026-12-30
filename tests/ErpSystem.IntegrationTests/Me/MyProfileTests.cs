#region
using System.Net;
using ErpSystem.Application.Features.Me.DTOs;
using ErpSystem.Domain.Enums;
using ErpSystem.Domain.Identity;
using ErpSystem.Domain.Models.Organisation;
using ErpSystem.IntegrationTests.Setup;
#endregion

namespace ErpSystem.IntegrationTests.Me;

// The position on the page "My profile".
[Collection(ApiCollection.Name)]
public class MyProfileTests : ApiTestBase
{
    private const string ProfileUrl = "api/v1/me/profile";

    public MyProfileTests(ErpSystemApi api) : base(api)
    {
    }

    #region Helpers
    // The owner of a company with a manager under them. Each one has a login.
    private async Task<(ApplicationUser Owner, ApplicationUser Manager)> AddOwnerAndManagerAsync()
    {
        var code = Guid.NewGuid().ToString("N")[..12].ToUpper();
        var company = new Company { Code = code, NameEn = "Company " + code };
        var department = new Department { Company = company, Code = "IT", NameEn = "Technology" };
        var ownerLogin = await CreateLoginAsync(roles: AppRole.Employee);
        var managerLogin = await CreateLoginAsync(roles: AppRole.Employee);

        Employee NewEmployee(PositionLevel level, ApplicationUser login) => new()
        {
            Company = company, Department = department, EmployeeCode = $"{code}-{level}", NameEn = level.ToString(), PositionLevel = level, UserId = login.Id,
            JobTitle = new JobTitle { NameEn = $"{level} {code}", PositionLevel = level }
        };

        await using var context = Api.CreateContext();
        var owner = NewEmployee(PositionLevel.Owner, ownerLogin);
        context.Add(owner);
        await context.SaveChangesAsync();
        var manager = NewEmployee(PositionLevel.Manager, managerLogin);
        manager.ManagerEmployeeId = owner.EmployeeId;
        manager.ManagerLevel = PositionLevel.Owner;
        context.Add(manager);
        await context.SaveChangesAsync();
        return (ownerLogin, managerLogin);
    }
    #endregion

    [Fact]
    public async Task Profile_Should_GiveEachPersonTheirOwnPosition()
    {
        var (owner, manager) = await AddOwnerAndManagerAsync();

        var response = await (await SignInAsync(manager)).GetAsync(ProfileUrl);

        Assert.True(response.Headers.CacheControl!.NoStore);
        Assert.Contains("\"positionLevel\":\"Manager\"", await response.Content.ReadAsStringAsync());   // the word, not the number
        Assert.Equal(PositionLevel.Owner, (await ReadDataAsync<MyProfileResponse>(await (await SignInAsync(owner)).GetAsync(ProfileUrl))).PositionLevel);
    }

    [Theory]   // the first HR login and the system admin have no employee
    [InlineData(AppRole.HrAdmin)]
    [InlineData(AppRole.SystemAdmin)]
    public async Task Profile_Should_SayNull_When_TheLoginHasNoEmployee(AppRole role)
    {
        var response = await (await SignInAsync(await CreateLoginAsync(roles: role))).GetAsync(ProfileUrl);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("\"positionLevel\":null", await response.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task Profile_Should_Refuse_When_NotSignedIn_OrTheFirstPasswordIsNotChanged()
    {
        await ReadErrorAsync(await Api.CreateDevice().GetAsync(ProfileUrl), HttpStatusCode.Unauthorized);

        var device = await SignInAsync(await CreateLoginAsync(mustChangePassword: true, AppRole.Employee));
        await ReadErrorAsync(await device.GetAsync(ProfileUrl), HttpStatusCode.Forbidden);
    }
}
