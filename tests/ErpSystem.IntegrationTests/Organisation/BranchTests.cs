#region
using System.Net;
using System.Net.Http.Json;
using ErpSystem.Application.Common.Models;
using ErpSystem.Application.Features.Branches.DTOs;
using ErpSystem.Application.Features.Companies.DTOs;
using ErpSystem.Domain.Enums;
using ErpSystem.Domain.Models.Organisation;
using ErpSystem.IntegrationTests.Setup;
#endregion

namespace ErpSystem.IntegrationTests.Organisation;

// HR-01, branches. The row numbers are those of the table in 02-HR.md.
[Collection(ApiCollection.Name)]
public class BranchTests : ApiTestBase
{
    private const string Url = "api/v1/branches";
    private const string CompaniesUrl = "api/v1/companies";

    public BranchTests(ErpSystemApi api) : base(api)
    {
    }

    #region Helpers
    private async Task<HttpClient> HebaAsync() => await SignInAsync(await CreateLoginAsync(roles: AppRole.HrAdmin));

    private static async Task<int> AddCompanyAsync(HttpClient heba)
    {
        var code = Guid.NewGuid().ToString("N")[..12];
        return (await ReadDataAsync<CompanyResponse>(await heba.PostAsJsonAsync(CompaniesUrl, new { code, nameEn = "Company " + code }), HttpStatusCode.Created)).CompanyId;
    }

    private static async Task<BranchResponse> AddAsync(HttpClient heba, int companyId, string nameEn)
    {
        return await ReadDataAsync<BranchResponse>(await heba.PostAsJsonAsync(Url, new { companyId, nameEn }), HttpStatusCode.Created);
    }
    #endregion

    [Fact]   // rows 11 and 12
    public async Task Branch_Should_BeAddedAndRenamed_WithANameUsedOnceInTheCompany()
    {
        var heba = await HebaAsync();
        var one = await AddCompanyAsync(heba);
        var two = await AddCompanyAsync(heba);
        var cairo = await AddAsync(heba, one, "Cairo");
        var giza = await AddAsync(heba, one, "Giza");
        await AddAsync(heba, two, "Cairo");   // another company may use the same name

        await ReadErrorAsync(await heba.PostAsJsonAsync(Url, new { companyId = one, nameEn = " cairo " }), HttpStatusCode.Conflict);
        await ReadErrorAsync(await heba.PutAsJsonAsync($"{Url}/{giza.BranchId}", new { nameEn = "Cairo" }), HttpStatusCode.Conflict);

        // companyId in the body of an edit is ignored: a branch does not move
        var renamed = await ReadDataAsync<BranchResponse>(await heba.PutAsJsonAsync($"{Url}/{cairo.BranchId}", new { nameEn = "New Cairo", nameAr = " ", companyId = two }));
        Assert.Equal(("New Cairo", null, one), (renamed.NameEn, renamed.NameAr, renamed.CompanyId));

        var page = await ReadDataAsync<PagedResult<BranchResponse>>(await heba.GetAsync($"{Url}?companyId={one}"));
        Assert.Equal(["Giza", "New Cairo"], page.Items.Select(b => b.NameEn));
    }

    [Fact]   // row 13
    public async Task Create_Should_Refuse_When_CompanyIsMissingOrNotActive()
    {
        var heba = await HebaAsync();
        var company = await AddCompanyAsync(heba);
        await heba.PostAsync($"{CompaniesUrl}/{company}/deactivate", null);

        await ReadErrorAsync(await heba.PostAsJsonAsync(Url, new { companyId = company, nameEn = "Cairo" }), HttpStatusCode.UnprocessableEntity);
        await ReadErrorAsync(await heba.PostAsJsonAsync(Url, new { companyId = 999999, nameEn = "Cairo" }), HttpStatusCode.UnprocessableEntity);
        await ReadErrorAsync(await heba.PostAsJsonAsync(Url, new { nameEn = "Cairo" }), HttpStatusCode.BadRequest);
    }

    [Fact]   // row 14
    public async Task Deactivate_Should_Refuse_When_ADepartmentIsThere()
    {
        var heba = await HebaAsync();
        var company = await AddCompanyAsync(heba);
        var branch = await AddAsync(heba, company, "Cairo");
        var department = new Department { CompanyId = company, BranchId = branch.BranchId, Code = "IT", NameEn = "IT" };
        await using var context = Api.CreateContext();
        context.Departments.Add(department);
        await context.SaveChangesAsync();

        var error = await ReadErrorAsync(await heba.PostAsync($"{Url}/{branch.BranchId}/deactivate", null), HttpStatusCode.UnprocessableEntity);
        Assert.Contains("active departments: 1", error.Message);

        department.IsActive = false;
        await context.SaveChangesAsync();
        Assert.False((await ReadDataAsync<BranchResponse>(await heba.PostAsync($"{Url}/{branch.BranchId}/deactivate", null))).IsActive);

        // The company stops, so the branch can't start alone.
        await heba.PostAsync($"{CompaniesUrl}/{company}/deactivate", null);
        await ReadErrorAsync(await heba.PostAsync($"{Url}/{branch.BranchId}/activate", null), HttpStatusCode.UnprocessableEntity);
    }

    [Fact]   // row 8
    public async Task Branches_Should_BeWrittenByHrOnly()
    {
        var admin = await SignInAsync(await CreateLoginAsync(roles: AppRole.SystemAdmin));
        var nada = await SignInAsync(await CreateLoginAsync(roles: AppRole.Employee));

        Assert.Equal(HttpStatusCode.OK, (await admin.GetAsync(Url)).StatusCode);
        await ReadErrorAsync(await nada.GetAsync(Url), HttpStatusCode.Forbidden);
        foreach (var device in new[] { admin, nada })
        {
            await ReadErrorAsync(await device.PostAsJsonAsync(Url, new { companyId = 1, nameEn = "No" }), HttpStatusCode.Forbidden);
            await ReadErrorAsync(await device.PutAsJsonAsync($"{Url}/1", new { nameEn = "No" }), HttpStatusCode.Forbidden);
            await ReadErrorAsync(await device.PostAsync($"{Url}/1/deactivate", null), HttpStatusCode.Forbidden);
            await ReadErrorAsync(await device.PostAsync($"{Url}/1/activate", null), HttpStatusCode.Forbidden);
        }
    }
}
