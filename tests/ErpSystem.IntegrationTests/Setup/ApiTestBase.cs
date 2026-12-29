#region
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using ErpSystem.Application.Common.Models;
using ErpSystem.Application.Features.Auth.DTOs;
using ErpSystem.Domain.Enums;
using ErpSystem.Domain.Identity;
using ErpSystem.Domain.Models.Organisation;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
#endregion

namespace ErpSystem.IntegrationTests.Setup;

// What every API test needs: make a login, sign in, change password.
public abstract class ApiTestBase
{
    protected const string Password = "Temp2026X";
    protected const string LoginUrl = "api/v1/auth/login";
    protected const string ChangePasswordUrl = "api/v1/auth/change-password";

    protected ErpSystemApi Api { get; }

    protected ApiTestBase(ErpSystemApi api)
    {
        Api = api;
    }

    // A new login for each test, so tests don't disturb each other.
    protected async Task<ApplicationUser> CreateLoginAsync(bool mustChangePassword = false, params AppRole[] roles)
    {
        using var scope = Api.Services.CreateScope();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();

        var name = "u" + Guid.NewGuid().ToString("N")[..12];
        var user = new ApplicationUser { UserName = name, Email = name + "@example.com", MustChangePassword = mustChangePassword };
        Assert.True((await userManager.CreateAsync(user, Password)).Succeeded);
        Assert.True((await userManager.AddToRolesAsync(user, roles.Select(r => r.ToString()))).Succeeded);
        return user;
    }

    protected static Task<HttpResponseMessage> LoginAsync(HttpClient device, string? userNameOrEmail, string password = Password)
    {
        return device.PostAsJsonAsync(LoginUrl, new { userNameOrEmail, password });
    }

    // Signs in and keeps the access token on the device, as the screen does.
    protected async Task<HttpClient> SignInAsync(ApplicationUser user, string password = Password)
    {
        var device = Api.CreateDevice();
        var response = await LoginAsync(device, user.UserName, password);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        UseToken(device, await ReadLoginAsync(response));
        return device;
    }

    protected static void UseToken(HttpClient device, LoginResponse login)
    {
        device.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", login.AccessToken);
    }

    protected static Task<HttpResponseMessage> ChangePasswordAsync(HttpClient device, string currentPassword, string newPassword, string? confirmPassword = null)
    {
        return device.PostAsJsonAsync(ChangePasswordUrl, new { currentPassword, newPassword, confirmPassword = confirmPassword ?? newPassword });
    }

    protected static async Task<T> ReadDataAsync<T>(HttpResponseMessage response, HttpStatusCode expected = HttpStatusCode.OK)
    {
        Assert.Equal(expected, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<ApiResponse<T>>())!.Data!;
    }

    protected static async Task<LoginResponse> ReadLoginAsync(HttpResponseMessage response)
    {
        return (await response.Content.ReadFromJsonAsync<ApiResponse<LoginResponse>>())!.Data!;
    }

    protected static async Task<ErrorResponse> ReadErrorAsync(HttpResponseMessage response, HttpStatusCode expected)
    {
        Assert.Equal(expected, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<ErrorResponse>())!;
    }

    protected async Task<ApplicationUser> ReloadAsync(ApplicationUser user)
    {
        await using var context = Api.CreateContext();
        return await context.Users.AsNoTracking().SingleAsync(u => u.Id == user.Id);
    }

    // An owner, because an owner reports to nobody, so one employee is enough.
    protected async Task<Employee> CreateEmployeeAsync(ApplicationUser user, string name)
    {
        var company = new Company { Code = user.UserName!, NameEn = "Test company" };
        await using var context = Api.CreateContext();
        var employee = new Employee
        {
            EmployeeCode = user.UserName!,
            NameEn = name,
            UserId = user.Id,
            Company = company,
            Department = new Department { Code = "HO", NameEn = "Head office", Company = company },
            JobTitle = new JobTitle { NameEn = "Company Owner", PositionLevel = PositionLevel.Owner },
            PositionLevel = PositionLevel.Owner
        };
        context.Employees.Add(employee);
        await context.SaveChangesAsync();
        return employee;
    }

    // Instead of waiting 5 minutes: the end of the lock is moved to the past. Or to the far future, for a disabled login.
    protected async Task SetLockoutEndAsync(ApplicationUser user, DateTimeOffset end)
    {
        await using var context = Api.CreateContext();
        await context.Users.Where(u => u.Id == user.Id).ExecuteUpdateAsync(update => update.SetProperty(u => u.LockoutEnd, end));
    }

    // Runs the test as if these were the only admins. The others are disabled, and opened again at the end.
    protected async Task WithOnlyTheseAdminsAsync(ApplicationUser[] admins, Func<Task> test)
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
}
