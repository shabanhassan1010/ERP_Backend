#region
using System.Net;
using System.Net.Http.Json;
using ErpSystem.Application.Common.Models;
using ErpSystem.Application.Features.Employees.DTOs;
using ErpSystem.Domain.Enums;
using ErpSystem.Domain.Models.Organisation;
using ErpSystem.IntegrationTests.Setup;
using Microsoft.EntityFrameworkCore;
#endregion

namespace ErpSystem.IntegrationTests.Organisation;

// HR-02. The row numbers are those of the table in 02-HR.md.
[Collection(ApiCollection.Name)]
public class EmployeeTests : ApiTestBase
{
    private const string Url = "api/v1/employees";

    public EmployeeTests(ErpSystemApi api) : base(api)
    {
    }

    #region Helpers
    // A company with the departments IT and HR, and one job title for each position. Every test has its own.
    private sealed record Place(HttpClient Heba, string Company, int CompanyId, int ItId, int HrId, Dictionary<PositionLevel, int> Titles);

    private async Task<Place> NewPlaceAsync(string? companyCode = null, string departmentCode = "IT")
    {
        companyCode ??= Guid.NewGuid().ToString("N")[..12].ToUpper();
        var company = new Company { Code = companyCode, NameEn = "Company " + companyCode };
        var it = new Department { Company = company, Code = departmentCode, NameEn = "Technology" };
        var hr = new Department { Company = company, Code = "HR", NameEn = "People" };
        var titles = Enum.GetValues<PositionLevel>().Select(level => new JobTitle { NameEn = $"{level} {companyCode}", PositionLevel = level }).ToList();

        await using var context = Api.CreateContext();
        context.AddRange(it, hr);
        context.AddRange(titles);
        await context.SaveChangesAsync();

        var heba = await SignInAsync(await CreateLoginAsync(roles: AppRole.HrAdmin));
        return new Place(heba, companyCode, company.CompanyId, it.DepartmentId, hr.DepartmentId, titles.ToDictionary(t => t.PositionLevel, t => t.JobTitleId));
    }

    private static Task<HttpResponseMessage> PostAsync(Place place, PositionLevel level, string nameEn, int? managerEmployeeId = null, int? departmentId = null)
    {
        return place.Heba.PostAsJsonAsync(Url, new { nameEn, departmentId = departmentId ?? place.ItId, jobTitleId = place.Titles[level], managerEmployeeId });
    }

    private static async Task<CreateEmployeeResponse> AddAsync(Place place, PositionLevel level, string nameEn, int? managerEmployeeId = null, int? departmentId = null)
    {
        return await ReadDataAsync<CreateEmployeeResponse>(await PostAsync(place, level, nameEn, managerEmployeeId, departmentId), HttpStatusCode.Created);
    }

    private static async Task<EmployeeResponse> GetAsync(Place place, EmployeeResponse employee)
    {
        return await ReadDataAsync<EmployeeResponse>(await place.Heba.GetAsync($"{Url}/{employee.EmployeeId}"));
    }

    private static async Task<List<PossibleManagerResponse>> GetPossibleManagersAsync(Place place, PositionLevel level)
    {
        return await ReadDataAsync<List<PossibleManagerResponse>>(await place.Heba.GetAsync($"{Url}/possible-managers?departmentId={place.ItId}&jobTitleId={place.Titles[level]}"));
    }
    #endregion

    #region The code
    [Fact]   // rows 25 and 26
    public async Task Code_Should_CountInsideTheDepartment()
    {
        var place = await NewPlaceAsync();

        var owner = await AddAsync(place, PositionLevel.Owner, "Nabil", departmentId: place.HrId);
        var one = await AddAsync(place, PositionLevel.Employee, "Nada");
        var two = await AddAsync(place, PositionLevel.Employee, "Karim");

        Assert.Equal(($"{place.Company}-HR-001", $"{place.Company}-IT-001", $"{place.Company}-IT-002"),
            (owner.Employee.EmployeeCode, one.Employee.EmployeeCode, two.Employee.EmployeeCode));
    }

    [Fact]   // row 27
    public async Task Code_Should_NeverRepeat_When_PeopleAreAddedTogether_OrMoveAway()
    {
        var place = await NewPlaceAsync();
        await AddAsync(place, PositionLevel.Owner, "Nabil");

        var answers = await Task.WhenAll(Enumerable.Range(0, 8).Select(i => PostAsync(place, PositionLevel.Employee, "Person " + i)));

        var codes = new List<string>();
        foreach (var answer in answers)
            codes.Add((await ReadDataAsync<CreateEmployeeResponse>(answer, HttpStatusCode.Created)).Employee.EmployeeCode);
        Assert.Equal(Enumerable.Range(2, 8).Select(n => $"{place.Company}-IT-{n:D3}"), codes.Order());

        // Two of them move to HR. A count of the people in IT would now give a number that somebody has.
        await using var context = Api.CreateContext();
        await context.Employees.Where(e => codes.Take(2).Contains(e.EmployeeCode)).ExecuteUpdateAsync(update => update.SetProperty(e => e.DepartmentId, place.HrId));
        Assert.Equal($"{place.Company}-IT-010", (await AddAsync(place, PositionLevel.Employee, "Next")).Employee.EmployeeCode);
    }

    [Fact]
    public async Task Code_Should_NotLoseANumber_When_TheEmployeeIsRefused()
    {
        var place = await NewPlaceAsync();

        await ReadErrorAsync(await PostAsync(place, PositionLevel.Employee, "Too early"), HttpStatusCode.UnprocessableEntity);

        Assert.EndsWith("-IT-001", (await AddAsync(place, PositionLevel.Owner, "Nabil")).Employee.EmployeeCode);
    }

    [Fact]
    public async Task Code_Should_FitTheLongestCodes_AndSkipATakenOne()
    {
        // Company X-A with department B, and company X with department A-B: both make X-A-B-001.
        var x = Guid.NewGuid().ToString("N")[..18].ToUpper();
        var first = await NewPlaceAsync(x + "-A", new string('B', 20));
        var second = await NewPlaceAsync(x, "A-" + new string('B', 18));
        Assert.Equal(20 + 1 + 20 + 1 + 3, (await AddAsync(first, PositionLevel.Owner, "One")).Employee.EmployeeCode.Length);

        await using var context = Api.CreateContext();
        await context.Employees.Where(e => e.CompanyId == first.CompanyId).ExecuteUpdateAsync(update => update.SetProperty(e => e.EmployeeCode, $"{x}-A-{new string('B', 18)}-001"));
        Assert.EndsWith("-002", (await AddAsync(second, PositionLevel.Owner, "Two")).Employee.EmployeeCode);
    }
    #endregion

    #region Who reports to whom
    [Fact]   // row 28
    public async Task Company_Should_HaveItsOwnerFirst_AndOnlyOne()
    {
        var place = await NewPlaceAsync();

        foreach (var level in new[] { PositionLevel.Manager, PositionLevel.Supervisor, PositionLevel.Employee })
            await ReadErrorAsync(await PostAsync(place, level, "Too early"), HttpStatusCode.UnprocessableEntity);

        var answers = await Task.WhenAll(PostAsync(place, PositionLevel.Owner, "Nabil"), PostAsync(place, PositionLevel.Owner, "Mazen", departmentId: place.HrId));
        Assert.Equal([HttpStatusCode.Created, HttpStatusCode.Conflict], answers.Select(a => a.StatusCode).Order());
        await ReadErrorAsync(await PostAsync(place, PositionLevel.Owner, "Third"), HttpStatusCode.Conflict);
        Assert.Empty(await GetPossibleManagersAsync(place, PositionLevel.Owner));
    }

    [Fact]   // row 29
    public async Task People_Should_ReportToThePositionAbove()
    {
        var place = await NewPlaceAsync();
        var owner = await AddAsync(place, PositionLevel.Owner, "Nabil");
        var manager = await AddAsync(place, PositionLevel.Manager, "Ahmed");
        var supervisor = await AddAsync(place, PositionLevel.Supervisor, "Sara");
        var employee = await AddAsync(place, PositionLevel.Employee, "Nada");

        Assert.Null(owner.Employee.ManagerEmployeeId);
        Assert.Equal(("Nabil", "Ahmed", "Sara"), (manager.Employee.ManagerName, supervisor.Employee.ManagerName, employee.Employee.ManagerName));
        Assert.Equal((PositionLevel.Employee, false, true), (employee.Employee.PositionLevel, employee.Employee.HasLogin, employee.Employee.IsActive));
    }

    [Fact]   // rows 30 and 31
    public async Task WaitingPeople_Should_MoveToTheNewSupervisorAndManager()
    {
        var place = await NewPlaceAsync();
        await AddAsync(place, PositionLevel.Owner, "Nabil");
        var nada = await AddAsync(place, PositionLevel.Employee, "Nada");
        Assert.Equal("Nabil", nada.Employee.ManagerName);   // IT has nobody yet, so the owner

        var ahmed = await AddAsync(place, PositionLevel.Manager, "Ahmed");
        Assert.Equal(["Nada"], ahmed.MovedEmployees.Select(e => e.NameEn));
        Assert.Equal("Ahmed", (await GetAsync(place, nada.Employee)).ManagerName);

        var sara = await AddAsync(place, PositionLevel.Supervisor, "Sara");
        Assert.Equal(["Nada"], sara.MovedEmployees.Select(e => e.NameEn));
        Assert.Equal("Sara", (await GetAsync(place, nada.Employee)).ManagerName);

        // A second manager or supervisor takes nobody away from the first.
        Assert.Empty((await AddAsync(place, PositionLevel.Supervisor, "Omar", ahmed.Employee.EmployeeId)).MovedEmployees);
        Assert.Empty((await AddAsync(place, PositionLevel.Manager, "Laila")).MovedEmployees);
        Assert.Equal("Sara", (await GetAsync(place, nada.Employee)).ManagerName);

        // Only the first manager and the first supervisor get the role of the department.
        await using var context = Api.CreateContext();
        var roles = await context.DepartmentRoles.Where(r => r.DepartmentId == place.ItId).OrderBy(r => r.DepartmentRoleId).ToListAsync();
        Assert.Equal([(ahmed.Employee.EmployeeId, true, false), (sara.Employee.EmployeeId, false, true)], roles.Select(r => (r.EmployeeId, r.IsManager, r.IsSupervisor)));
    }

    [Fact]   // rows 32 and 33
    public async Task Hr_Should_Choose_When_MoreThanOnePersonFits()
    {
        var place = await NewPlaceAsync();
        var owner = await AddAsync(place, PositionLevel.Owner, "Nabil");
        await AddAsync(place, PositionLevel.Supervisor, "Sara");
        var omar = await AddAsync(place, PositionLevel.Supervisor, "Omar");
        Assert.Equal(["Omar", "Sara"], (await GetPossibleManagersAsync(place, PositionLevel.Employee)).Select(p => p.NameEn));

        var error = await ReadErrorAsync(await PostAsync(place, PositionLevel.Employee, "Nada"), HttpStatusCode.BadRequest);
        Assert.Equal(["managerEmployeeId"], error.Errors!.Keys);
        await ReadErrorAsync(await PostAsync(place, PositionLevel.Employee, "Nada", owner.Employee.EmployeeId), HttpStatusCode.UnprocessableEntity);

        Assert.Equal("Omar", (await AddAsync(place, PositionLevel.Employee, "Nada", omar.Employee.EmployeeId)).Employee.ManagerName);
    }
    #endregion

    #region Edit
    [Fact]   // rows 34 and 35
    public async Task Update_Should_ChangeTheFieldsAndTheManager_ButNotThePosition()
    {
        var place = await NewPlaceAsync();
        await AddAsync(place, PositionLevel.Owner, "Nabil");
        var sara = await AddAsync(place, PositionLevel.Supervisor, "Sara");
        var omar = await AddAsync(place, PositionLevel.Supervisor, "Omar");
        var nada = await AddAsync(place, PositionLevel.Employee, "Nada", sara.Employee.EmployeeId);
        var url = $"{Url}/{nada.Employee.EmployeeId}";
        var title = place.Titles[PositionLevel.Employee];

        // employeeCode and departmentId in the body are ignored
        var saved = await ReadDataAsync<EmployeeResponse>(await place.Heba.PutAsJsonAsync(url, new
        {
            nameEn = " Nada Ali ", nameAr = "ندى", email = "nada@example.com", hireDate = "2026-12-01", jobTitleId = title,
            managerEmployeeId = omar.Employee.EmployeeId, employeeCode = "X", departmentId = place.HrId
        }));

        Assert.Equal(("Nada Ali", "ندى", "nada@example.com", new DateOnly(2026, 12, 1), "Omar"), (saved.NameEn, saved.NameAr, saved.Email, saved.HireDate, saved.ManagerName));
        Assert.Equal((nada.Employee.EmployeeCode, place.ItId), (saved.EmployeeCode, saved.DepartmentId));
        await ReadErrorAsync(await place.Heba.PutAsJsonAsync(url, new { nameEn = "Nada", jobTitleId = place.Titles[PositionLevel.Manager], managerEmployeeId = omar.Employee.EmployeeId }), HttpStatusCode.UnprocessableEntity);
        await ReadErrorAsync(await place.Heba.PutAsJsonAsync(url, new { nameEn = "Nada", jobTitleId = title, managerEmployeeId = nada.Employee.EmployeeId }), HttpStatusCode.UnprocessableEntity);
        await ReadErrorAsync(await place.Heba.PutAsJsonAsync($"{Url}/999999", new { nameEn = "Nada", jobTitleId = title }), HttpStatusCode.NotFound);
    }
    #endregion

    #region Checks and lists
    [Fact]   // row 36
    public async Task Create_Should_Refuse_When_DepartmentOrTitleIsNotActive_OrAFieldIsWrong()
    {
        var place = await NewPlaceAsync();
        await AddAsync(place, PositionLevel.Owner, "Nabil");
        await place.Heba.PostAsync($"api/v1/departments/{place.HrId}/deactivate", null);
        await place.Heba.PostAsync($"api/v1/job-titles/{place.Titles[PositionLevel.Manager]}/deactivate", null);

        await ReadErrorAsync(await PostAsync(place, PositionLevel.Employee, "Nada", departmentId: place.HrId), HttpStatusCode.UnprocessableEntity);
        await ReadErrorAsync(await PostAsync(place, PositionLevel.Manager, "Ahmed"), HttpStatusCode.UnprocessableEntity);
        var error = await ReadErrorAsync(await place.Heba.PostAsJsonAsync(Url, new { nameEn = " ", email = "wrong" }), HttpStatusCode.BadRequest);
        Assert.Equal(["departmentId", "email", "jobTitleId", "nameEn"], error.Errors!.Keys.Order());
    }

    [Fact]   // row 37
    public async Task List_Should_FilterAndSearch()
    {
        var place = await NewPlaceAsync();
        await AddAsync(place, PositionLevel.Owner, "Nabil", departmentId: place.HrId);
        await AddAsync(place, PositionLevel.Employee, "Nada");

        async Task<IEnumerable<string>> NamesAsync(string filter) =>
            (await ReadDataAsync<PagedResult<EmployeeResponse>>(await place.Heba.GetAsync($"{Url}?companyId={place.CompanyId}{filter}"))).Items.Select(e => e.NameEn);

        Assert.Equal(["Nabil", "Nada"], await NamesAsync(""));
        Assert.Equal(["Nada"], await NamesAsync($"&departmentId={place.ItId}"));
        Assert.Equal(["Nabil"], await NamesAsync("&search=-hr-001"));
        Assert.Empty(await NamesAsync("&isActive=false"));
    }

    [Fact]   // row 38
    public async Task Employees_Should_BeWrittenByHrOnly()
    {
        var admin = await SignInAsync(await CreateLoginAsync(roles: AppRole.SystemAdmin));
        var nada = await SignInAsync(await CreateLoginAsync(roles: AppRole.Employee));

        Assert.Equal(HttpStatusCode.OK, (await admin.GetAsync(Url)).StatusCode);
        await ReadErrorAsync(await nada.GetAsync(Url), HttpStatusCode.Forbidden);
        await ReadErrorAsync(await nada.GetAsync(Url + "/1"), HttpStatusCode.Forbidden);
        await ReadErrorAsync(await nada.GetAsync(Url + "/possible-managers"), HttpStatusCode.Forbidden);
        foreach (var device in new[] { admin, nada })
        {
            await ReadErrorAsync(await device.PostAsJsonAsync(Url, new { }), HttpStatusCode.Forbidden);
            await ReadErrorAsync(await device.PutAsJsonAsync(Url + "/1", new { }), HttpStatusCode.Forbidden);
        }
    }
    #endregion
}
