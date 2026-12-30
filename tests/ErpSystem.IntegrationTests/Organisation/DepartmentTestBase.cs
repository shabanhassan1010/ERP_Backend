#region
using System.Net;
using System.Net.Http.Json;
using ErpSystem.Application.Common.Models;
using ErpSystem.Application.Features.Employees.DTOs;
using ErpSystem.Application.Features.Notifications.DTOs;
using ErpSystem.Domain.Enums;
using ErpSystem.Domain.Models.Organisation;
using ErpSystem.IntegrationTests.Setup;
using Microsoft.EntityFrameworkCore;
#endregion

namespace ErpSystem.IntegrationTests.Organisation;

// For the tests that move people inside one department: promotions, leaving and coming back.
public abstract class DepartmentTestBase : ApiTestBase
{
    protected const string Url = "api/v1/employees";

    protected DepartmentTestBase(ErpSystemApi api) : base(api)
    {
    }

    // A company with one department, its owner Nabil, and one job title for each position. Every test has its own.
    protected sealed record Place(HttpClient Heba, int DepartmentId, Dictionary<PositionLevel, int> Titles, EmployeeResponse Nabil);

    protected async Task<Place> NewPlaceAsync()
    {
        var code = Guid.NewGuid().ToString("N")[..12].ToUpper();
        var department = new Department { Company = new Company { Code = code, NameEn = "Company " + code }, Code = "HR", NameEn = "People" };
        var titles = Enum.GetValues<PositionLevel>().Select(level => new JobTitle { NameEn = $"{level} {code}", PositionLevel = level }).ToList();
        await using var context = Api.CreateContext();
        context.Add(department);
        context.AddRange(titles);
        await context.SaveChangesAsync();

        var heba = await SignInAsync(await CreateLoginAsync(roles: AppRole.HrAdmin));
        var place = new Place(heba, department.DepartmentId, titles.ToDictionary(t => t.PositionLevel, t => t.JobTitleId), null!);
        return place with { Nabil = await AddAsync(place, PositionLevel.Owner, "Nabil") };
    }

    protected static async Task<EmployeeResponse> AddAsync(Place place, PositionLevel level, string nameEn, EmployeeResponse? manager = null)
    {
        var body = new { nameEn, departmentId = place.DepartmentId, jobTitleId = place.Titles[level], managerEmployeeId = manager?.EmployeeId };
        return (await ReadDataAsync<CreateEmployeeResponse>(await place.Heba.PostAsJsonAsync(Url, body), HttpStatusCode.Created)).Employee;
    }

    protected static async Task<string?> ManagerOfAsync(Place place, EmployeeResponse employee)
    {
        return (await ReadDataAsync<EmployeeResponse>(await place.Heba.GetAsync($"{Url}/{employee.EmployeeId}"))).ManagerName;
    }

    // Directly in the database, for the tests where leaving is not the subject.
    protected async Task LeaveAsync(EmployeeResponse employee)
    {
        await using var context = Api.CreateContext();
        await context.Employees.Where(e => e.EmployeeId == employee.EmployeeId).ExecuteUpdateAsync(update => update.SetProperty(e => e.IsActive, false));
    }

    // Every row of HR_DEPARTMENT_ROLE of the department: "Ahmed Manager now", "Sara Supervisor before".
    protected async Task<List<string>> LeadsAsync(Place place)
    {
        await using var context = Api.CreateContext();
        var roles = await context.DepartmentRoles.Include(r => r.Employee).Where(r => r.DepartmentId == place.DepartmentId).OrderBy(r => r.DepartmentRoleId).ToListAsync();
        return roles.Select(r => $"{r.Employee.NameEn} {(r.IsManager ? "Manager" : "Supervisor")} {(r.ValidTo is null ? "now" : "before")}").ToList();
    }

    protected async Task<HttpClient> SignInAsEmployeeAsync(EmployeeResponse employee, params AppRole[] roles)
    {
        var login = await CreateLoginAsync(roles: roles.Length == 0 ? [AppRole.Employee] : roles);
        await using (var context = Api.CreateContext())
            await context.Employees.Where(e => e.EmployeeId == employee.EmployeeId).ExecuteUpdateAsync(update => update.SetProperty(e => e.UserId, login.Id));
        return await SignInAsync(login);
    }

    protected static async Task<List<NotificationResponse>> BellAsync(HttpClient device)
    {
        return (await ReadDataAsync<PagedResult<NotificationResponse>>(await device.GetAsync("api/v1/me/notifications?pageSize=100"))).Items;
    }
}
