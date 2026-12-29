#region
using System.Net;
using System.Net.Http.Json;
using ErpSystem.Application.Common.Models;
using ErpSystem.Application.Features.Me;
using ErpSystem.Application.Features.Me.DTOs;
using ErpSystem.Domain.Enums;
using ErpSystem.Domain.Identity;
using ErpSystem.Domain.Models.Organisation;
using ErpSystem.IntegrationTests.Setup;
#endregion

namespace ErpSystem.IntegrationTests.Me;

// LG-06. The row numbers are those of the table in the user story. Row 4 is about the screen.
[Collection(ApiCollection.Name)]
public class MyAccessTests : ApiTestBase
{
    private const string AccessUrl = "api/v1/me/access";

    public MyAccessTests(ErpSystemApi api) : base(api)
    {
    }

    #region Helpers
    private static async Task<MyAccessResponse> ReadAccessAsync(HttpClient device)
    {
        var response = await device.GetAsync(AccessUrl);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.True(response.Headers.CacheControl!.NoStore);
        return (await response.Content.ReadFromJsonAsync<ApiResponse<MyAccessResponse>>())!.Data!;
    }

    // An owner, because an owner reports to nobody, so one employee is enough.
    private async Task CreateEmployeeAsync(ApplicationUser user, string name)
    {
        var company = new Company { Code = user.UserName!, NameEn = "Test company" };
        await using var context = Api.CreateContext();
        context.Employees.Add(new Employee
        {
            EmployeeCode = user.UserName!,
            NameEn = name,
            UserId = user.Id,
            Company = company,
            Department = new Department { Code = "HO", NameEn = "Head office", Company = company },
            JobTitle = new JobTitle { NameEn = "Company Owner", PositionLevel = PositionLevel.Owner },
            PositionLevel = PositionLevel.Owner
        });
        await context.SaveChangesAsync();
    }
    #endregion

    [Fact]   // row 1
    public async Task Access_Should_GiveAdminPagesAndNoTickets_ToTheSystemAdmin()
    {
        var admin = await CreateLoginAsync(roles: AppRole.SystemAdmin);

        var access = await ReadAccessAsync(await SignInAsync(admin));

        Assert.Equal([PageKeys.Profile, PageKeys.People, PageKeys.Users, PageKeys.WorkDomains], access.Pages);
        Assert.Equal(["SystemAdmin"], access.Roles);
        Assert.Equal(admin.UserName, access.DisplayName);   // no employee, so the user name
    }

    [Fact]   // row 2
    public async Task Access_Should_GiveHrPagesAndEmployeePages_ToTheHrSupervisor()
    {
        var heba = await CreateLoginAsync(roles: [AppRole.HrAdmin, AppRole.Employee]);
        await CreateEmployeeAsync(heba, "Heba Test");

        var access = await ReadAccessAsync(await SignInAsync(heba));

        Assert.Equal([PageKeys.Profile, PageKeys.Tickets, PageKeys.People], access.Pages);
        Assert.Equal(["Employee", "HrAdmin"], access.Roles);
        Assert.Equal(heba.UserName, access.UserName);
        Assert.Equal("Heba Test", access.DisplayName);
    }

    [Fact]   // rows 3 and 5
    public async Task Access_Should_GiveOnlyProfileAndTickets_ToAnEmployee()
    {
        var device = await SignInAsync(await CreateLoginAsync(roles: AppRole.Employee));

        Assert.Equal([PageKeys.Profile, PageKeys.Tickets], (await ReadAccessAsync(device)).Pages);
        await ReadErrorAsync(await device.GetAsync(ProbeController.AdminOnly), HttpStatusCode.Forbidden);   // the server is the real lock
    }

    [Fact]   // row 6
    public async Task Access_Should_Refuse_When_ThereIsNoToken()
    {
        await ReadErrorAsync(await Api.CreateDevice().GetAsync(AccessUrl), HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Access_Should_Refuse_When_FirstPasswordIsNotChanged()
    {
        var device = await SignInAsync(await CreateLoginAsync(mustChangePassword: true, AppRole.Employee));

        var error = await ReadErrorAsync(await device.GetAsync(AccessUrl), HttpStatusCode.Forbidden);

        Assert.Equal(ErrorCodes.PasswordChangeRequired, error.Code);
    }
}
