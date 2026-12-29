#region
using System.Net;
using System.Net.Http.Json;
using ErpSystem.Application.Common.Models;
using ErpSystem.Application.Features.Branches.DTOs;
using ErpSystem.Application.Features.Companies.DTOs;
using ErpSystem.Application.Features.Departments.DTOs;
using ErpSystem.Domain.Enums;
using ErpSystem.Domain.Models.Teams;
using ErpSystem.Domain.Models.WorkDomains;
using ErpSystem.IntegrationTests.Setup;
#endregion

namespace ErpSystem.IntegrationTests.Organisation;

// HR-01, departments. The row numbers are those of the table in 02-HR.md.
[Collection(ApiCollection.Name)]
public class DepartmentTests : ApiTestBase
{
    private const string Url = "api/v1/departments";

    public DepartmentTests(ErpSystemApi api) : base(api)
    {
    }

    #region Helpers
    private async Task<HttpClient> HebaAsync() => await SignInAsync(await CreateLoginAsync(roles: AppRole.HrAdmin));

    private static async Task<int> AddCompanyAsync(HttpClient heba)
    {
        var code = Guid.NewGuid().ToString("N")[..12];
        return (await ReadDataAsync<CompanyResponse>(await heba.PostAsJsonAsync("api/v1/companies", new { code, nameEn = "Company " + code }), HttpStatusCode.Created)).CompanyId;
    }

    private static async Task<int> AddBranchAsync(HttpClient heba, int companyId)
    {
        return (await ReadDataAsync<BranchResponse>(await heba.PostAsJsonAsync("api/v1/branches", new { companyId, nameEn = "Cairo" }), HttpStatusCode.Created)).BranchId;
    }

    private static async Task<DepartmentResponse> AddAsync(HttpClient heba, int companyId, string code = "IT", int? branchId = null)
    {
        return await ReadDataAsync<DepartmentResponse>(await heba.PostAsJsonAsync(Url, new { companyId, code, nameEn = code + " department", branchId }), HttpStatusCode.Created);
    }
    #endregion

    [Fact]   // rows 15 and 16
    public async Task Department_Should_BeAdded_WithACodeUsedOnceInTheCompany()
    {
        var heba = await HebaAsync();
        var one = await AddCompanyAsync(heba);
        var two = await AddCompanyAsync(heba);
        var branch = await AddBranchAsync(heba, one);

        var it = await AddAsync(heba, one, "it", branch);
        Assert.Equal(("IT", "Cairo", true), (it.Code, it.BranchName, it.IsActive));

        await ReadErrorAsync(await heba.PostAsJsonAsync(Url, new { companyId = one, code = "iT", nameEn = "Again" }), HttpStatusCode.Conflict);
        await AddAsync(heba, two);   // another company may use the same code

        var answers = await Task.WhenAll(Enumerable.Range(0, 5).Select(_ => heba.PostAsJsonAsync(Url, new { companyId = two, code = "HR", nameEn = "HR" })));
        Assert.Single(answers, a => a.StatusCode == HttpStatusCode.Created);
        Assert.Equal(4, answers.Count(a => a.StatusCode == HttpStatusCode.Conflict));
    }

    [Fact]   // row 17
    public async Task Department_Should_RefuseABranchOfAnotherCompany_OrAnInactiveOne()
    {
        var heba = await HebaAsync();
        var one = await AddCompanyAsync(heba);
        var two = await AddCompanyAsync(heba);
        var otherBranch = await AddBranchAsync(heba, two);
        var oldBranch = await AddBranchAsync(heba, one);
        await heba.PostAsync($"api/v1/branches/{oldBranch}/deactivate", null);
        var it = await AddAsync(heba, one);

        foreach (var branchId in new[] { otherBranch, oldBranch, 999999 })
        {
            await ReadErrorAsync(await heba.PostAsJsonAsync(Url, new { companyId = one, code = "HR", nameEn = "HR", branchId }), HttpStatusCode.UnprocessableEntity);
            await ReadErrorAsync(await heba.PutAsJsonAsync($"{Url}/{it.DepartmentId}", new { code = "IT", nameEn = "IT", branchId }), HttpStatusCode.UnprocessableEntity);
        }
        await ReadErrorAsync(await heba.PostAsJsonAsync(Url, new { companyId = 999999, code = "HR", nameEn = "HR" }), HttpStatusCode.UnprocessableEntity);
    }

    [Fact]   // row 18
    public async Task Update_Should_ChangeTheFields_ButNotTheCompany()
    {
        var heba = await HebaAsync();
        var one = await AddCompanyAsync(heba);
        var two = await AddCompanyAsync(heba);
        var branch = await AddBranchAsync(heba, one);
        var it = await AddAsync(heba, one);
        await AddAsync(heba, one, "HR");

        var saved = await ReadDataAsync<DepartmentResponse>(await heba.PutAsJsonAsync($"{Url}/{it.DepartmentId}", new { code = "tech", nameEn = " Technology ", branchId = branch, companyId = two }));

        Assert.Equal(("TECH", "Technology", branch, one), (saved.Code, saved.NameEn, saved.BranchId, saved.CompanyId));
        await ReadErrorAsync(await heba.PutAsJsonAsync($"{Url}/{it.DepartmentId}", new { code = "HR", nameEn = "HR" }), HttpStatusCode.Conflict);
        await ReadErrorAsync(await heba.PutAsJsonAsync($"{Url}/999999", new { code = "HR", nameEn = "HR" }), HttpStatusCode.NotFound);
    }

    [Fact]   // row 19
    public async Task Deactivate_Should_SayWhatStillUsesTheDepartment()
    {
        var heba = await HebaAsync();
        var employee = await CreateEmployeeAsync(await CreateLoginAsync(), "Owner Test");
        await using var context = Api.CreateContext();
        context.Teams.Add(new Team { DepartmentId = employee.DepartmentId, NameEn = "Network", IsActive = true });
        context.Teams.Add(new Team { DepartmentId = employee.DepartmentId, NameEn = "Old", IsActive = false });   // does not count
        context.WorkDomains.Add(new WorkDomain
        {
            Code = Guid.NewGuid().ToString("N")[..10], NameEn = "IT", OwnerDepartmentId = employee.DepartmentId, CompanyId = employee.CompanyId, IsActive = true
        });
        await context.SaveChangesAsync();

        var error = await ReadErrorAsync(await heba.PostAsync($"{Url}/{employee.DepartmentId}/deactivate", null), HttpStatusCode.UnprocessableEntity);

        Assert.Contains("employees: 1, teams: 1, work domains: 1.", error.Message);
    }

    [Fact]   // row 20
    public async Task InactiveDepartment_Should_StartAgain_OnlyWhenItsBranchIsActive()
    {
        var heba = await HebaAsync();
        var company = await AddCompanyAsync(heba);
        var branch = await AddBranchAsync(heba, company);
        var it = await AddAsync(heba, company, branchId: branch);

        Assert.False((await ReadDataAsync<DepartmentResponse>(await heba.PostAsync($"{Url}/{it.DepartmentId}/deactivate", null))).IsActive);
        await heba.PostAsync($"api/v1/branches/{branch}/deactivate", null);

        await ReadErrorAsync(await heba.PostAsync($"{Url}/{it.DepartmentId}/activate", null), HttpStatusCode.UnprocessableEntity);
        await heba.PostAsync($"api/v1/branches/{branch}/activate", null);
        Assert.True((await ReadDataAsync<DepartmentResponse>(await heba.PostAsync($"{Url}/{it.DepartmentId}/activate", null))).IsActive);
    }

    [Fact]
    public async Task List_Should_FilterByCompanyBranchAndWord()
    {
        var heba = await HebaAsync();
        var company = await AddCompanyAsync(heba);
        var branch = await AddBranchAsync(heba, company);
        await AddAsync(heba, company, "HR");
        await AddAsync(heba, company, "IT", branch);

        async Task<IEnumerable<string>> CodesAsync(string filter) =>
            (await ReadDataAsync<PagedResult<DepartmentResponse>>(await heba.GetAsync($"{Url}?companyId={company}{filter}"))).Items.Select(d => d.Code);

        Assert.Equal(["HR", "IT"], await CodesAsync(""));
        Assert.Equal(["IT"], await CodesAsync($"&branchId={branch}"));
        Assert.Equal(["HR"], await CodesAsync("&search=hr"));
        Assert.Empty(await CodesAsync("&isActive=false"));
    }

    [Fact]
    public async Task Create_Should_NameTheFields_When_TheyAreWrong()
    {
        var error = await ReadErrorAsync(await (await HebaAsync()).PostAsJsonAsync(Url, new { code = "I T", nameEn = "" }), HttpStatusCode.BadRequest);

        Assert.Equal(["code", "companyId", "nameEn"], error.Errors!.Keys.Order());
    }

    [Theory]   // row 24, for departments and job titles
    [InlineData("api/v1/departments")]
    [InlineData("api/v1/job-titles")]
    public async Task Writing_Should_BeForHrOnly(string url)
    {
        var admin = await SignInAsync(await CreateLoginAsync(roles: AppRole.SystemAdmin));
        var nada = await SignInAsync(await CreateLoginAsync(roles: AppRole.Employee));

        Assert.Equal(HttpStatusCode.OK, (await admin.GetAsync(url)).StatusCode);
        await ReadErrorAsync(await nada.GetAsync(url), HttpStatusCode.Forbidden);
        foreach (var device in new[] { admin, nada })
        {
            await ReadErrorAsync(await device.PostAsJsonAsync(url, new { }), HttpStatusCode.Forbidden);
            await ReadErrorAsync(await device.PutAsJsonAsync($"{url}/1", new { }), HttpStatusCode.Forbidden);
            await ReadErrorAsync(await device.PostAsync($"{url}/1/deactivate", null), HttpStatusCode.Forbidden);
            await ReadErrorAsync(await device.PostAsync($"{url}/1/activate", null), HttpStatusCode.Forbidden);
        }
    }
}
