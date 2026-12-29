#region
using System.Net;
using System.Net.Http.Json;
using ErpSystem.Application.Common.Models;
using ErpSystem.Application.Features.Companies.DTOs;
using ErpSystem.Domain.Enums;
using ErpSystem.Domain.Models.Organisation;
using ErpSystem.IntegrationTests.Setup;
using Microsoft.EntityFrameworkCore;
#endregion

namespace ErpSystem.IntegrationTests.Organisation;

// HR-01, companies. The row numbers are those of the table in 02-HR.md.
[Collection(ApiCollection.Name)]
public class CompanyTests : ApiTestBase
{
    private const string Url = "api/v1/companies";

    public CompanyTests(ErpSystemApi api) : base(api)
    {
    }

    #region Helpers
    private async Task<HttpClient> HebaAsync() => await SignInAsync(await CreateLoginAsync(roles: AppRole.HrAdmin));
    private static string NewCode() => Guid.NewGuid().ToString("N")[..12].ToUpper();

    private static async Task<CompanyResponse> AddAsync(HttpClient heba, int? parentCompanyId = null, string? code = null)
    {
        code ??= NewCode();
        return await ReadDataAsync<CompanyResponse>(
            await heba.PostAsJsonAsync(Url, new { code, nameEn = "Company " + code, parentCompanyId }), HttpStatusCode.Created);
    }

    private static Task<HttpResponseMessage> PutAsync(HttpClient heba, CompanyResponse company, int? parentCompanyId, string? code = null)
    {
        return heba.PutAsJsonAsync($"{Url}/{company.CompanyId}", new { code = code ?? company.Code, company.NameEn, parentCompanyId });
    }
    #endregion

    [Fact]   // rows 1 and 2
    public async Task Create_Should_SaveTheParentAndTheCompanyUnderIt()
    {
        var heba = await HebaAsync();
        var parent = await AddAsync(heba);

        var code = NewCode();
        var response = await heba.PostAsJsonAsync(Url, new { code = code.ToLower(), nameEn = "  Alex  ", nameAr = "الإسكندرية", parentCompanyId = parent.CompanyId });

        var company = await ReadDataAsync<CompanyResponse>(response, HttpStatusCode.Created);
        Assert.Equal((code, "Alex", "الإسكندرية", parent.NameEn, true), (company.Code, company.NameEn, company.NameAr, company.ParentCompanyName, company.IsActive));
        var saved = await ReadDataAsync<CompanyResponse>(await heba.GetAsync(response.Headers.Location));   // the address of the new company
        Assert.Equal(company.CompanyId, saved.CompanyId);
    }

    [Fact]   // row 3
    public async Task Create_Should_Refuse_When_CodeIsTaken_AlsoAtTheSameMoment()
    {
        var heba = await HebaAsync();
        var first = await AddAsync(heba);
        await ReadErrorAsync(await heba.PostAsJsonAsync(Url, new { code = first.Code.ToLower(), nameEn = "Copy" }), HttpStatusCode.Conflict);

        var code = NewCode();
        var answers = await Task.WhenAll(Enumerable.Range(0, 5).Select(_ => heba.PostAsJsonAsync(Url, new { code, nameEn = "Same" })));

        Assert.Single(answers, a => a.StatusCode == HttpStatusCode.Created);
        Assert.Equal(4, answers.Count(a => a.StatusCode == HttpStatusCode.Conflict));
    }

    [Fact]   // row 4
    public async Task Create_Should_NameTheFields_When_TheyAreWrong()
    {
        var error = await ReadErrorAsync(await (await HebaAsync()).PostAsJsonAsync(Url, new { code = "A B", nameEn = " " }), HttpStatusCode.BadRequest);

        Assert.Equal(["code", "nameEn"], error.Errors!.Keys.Order());
    }

    [Fact]   // row 5
    public async Task Update_Should_Refuse_When_ItMakesALoop()
    {
        var heba = await HebaAsync();
        var top = await AddAsync(heba);
        var middle = await AddAsync(heba, top.CompanyId);
        var bottom = await AddAsync(heba, middle.CompanyId);

        await ReadErrorAsync(await PutAsync(heba, top, top.CompanyId), HttpStatusCode.UnprocessableEntity);
        await ReadErrorAsync(await PutAsync(heba, top, bottom.CompanyId), HttpStatusCode.UnprocessableEntity);
        Assert.Equal(HttpStatusCode.OK, (await PutAsync(heba, bottom, top.CompanyId)).StatusCode);   // a normal move
    }

    [Fact]
    public async Task Update_Should_KeepItsOwnCode_ButNotTakeAnother()
    {
        var heba = await HebaAsync();
        var one = await AddAsync(heba);
        var two = await AddAsync(heba);

        Assert.Equal(HttpStatusCode.OK, (await PutAsync(heba, one, null)).StatusCode);
        await ReadErrorAsync(await PutAsync(heba, one, null, two.Code), HttpStatusCode.Conflict);
    }

    [Fact]   // row 6
    public async Task Deactivate_Should_SayWhatStillUsesTheCompany()
    {
        var heba = await HebaAsync();
        var parent = await AddAsync(heba);
        var child = await AddAsync(heba, parent.CompanyId);
        await using (var context = Api.CreateContext())
        {
            context.Branches.Add(new Branch { CompanyId = parent.CompanyId, NameEn = "Cairo" });
            context.Branches.Add(new Branch { CompanyId = parent.CompanyId, NameEn = "Old", IsActive = false });   // does not count
            await context.SaveChangesAsync();
        }

        var error = await ReadErrorAsync(await heba.PostAsync($"{Url}/{parent.CompanyId}/deactivate", null), HttpStatusCode.UnprocessableEntity);

        Assert.Contains("companies under it: 1, branches: 1.", error.Message);
        Assert.Equal(HttpStatusCode.OK, (await heba.PostAsync($"{Url}/{child.CompanyId}/deactivate", null)).StatusCode);
    }

    [Fact]
    public async Task Deactivate_Should_Refuse_When_EmployeesWorkThere()
    {
        var employee = await CreateEmployeeAsync(await CreateLoginAsync(), "Owner Test");

        var error = await ReadErrorAsync(await (await HebaAsync()).PostAsync($"{Url}/{employee.CompanyId}/deactivate", null), HttpStatusCode.UnprocessableEntity);

        Assert.Contains("departments: 1, employees: 1.", error.Message);
    }

    [Fact]   // row 7
    public async Task InactiveCompany_Should_NotBeAParent_UntilItIsActiveAgain()
    {
        var heba = await HebaAsync();
        var parent = await AddAsync(heba);
        var child = await AddAsync(heba, parent.CompanyId);
        await heba.PostAsync($"{Url}/{child.CompanyId}/deactivate", null);
        Assert.False((await ReadDataAsync<CompanyResponse>(await heba.PostAsync($"{Url}/{parent.CompanyId}/deactivate", null))).IsActive);

        await ReadErrorAsync(await heba.PostAsJsonAsync(Url, new { code = NewCode(), nameEn = "New", parentCompanyId = parent.CompanyId }), HttpStatusCode.UnprocessableEntity);
        await ReadErrorAsync(await heba.PostAsync($"{Url}/{child.CompanyId}/activate", null), HttpStatusCode.UnprocessableEntity);
        Assert.Equal(HttpStatusCode.OK, (await heba.PostAsync($"{Url}/{parent.CompanyId}/activate", null)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await heba.PostAsync($"{Url}/{child.CompanyId}/activate", null)).StatusCode);
    }

    [Fact]   // row 8
    public async Task Companies_Should_BeWrittenByHrOnly_AndReadByTheSystemAdminToo()
    {
        var admin = await SignInAsync(await CreateLoginAsync(roles: AppRole.SystemAdmin));
        var nada = await SignInAsync(await CreateLoginAsync(roles: AppRole.Employee));

        Assert.Equal(HttpStatusCode.OK, (await admin.GetAsync(Url)).StatusCode);
        await ReadErrorAsync(await nada.GetAsync(Url), HttpStatusCode.Forbidden);
        foreach (var device in new[] { admin, nada })
        {
            await ReadErrorAsync(await device.PostAsJsonAsync(Url, new { code = NewCode(), nameEn = "No" }), HttpStatusCode.Forbidden);
            await ReadErrorAsync(await device.PutAsJsonAsync($"{Url}/1", new { code = NewCode(), nameEn = "No" }), HttpStatusCode.Forbidden);
            await ReadErrorAsync(await device.PostAsync($"{Url}/1/deactivate", null), HttpStatusCode.Forbidden);
            await ReadErrorAsync(await device.PostAsync($"{Url}/1/activate", null), HttpStatusCode.Forbidden);
        }
    }

    [Fact]   // row 9
    public async Task List_Should_SearchFilterAndGivePages()
    {
        var heba = await HebaAsync();
        var word = NewCode();
        for (var i = 1; i <= 3; i++)
            await heba.PostAsJsonAsync(Url, new { code = $"{word}-{i}", nameEn = $"Name {i}" });

        var page = await ReadDataAsync<PagedResult<CompanyResponse>>(await heba.GetAsync($"{Url}?search={word}&page=2&pageSize=2&isActive=true"));

        Assert.Equal((3, 2, 2), (page.TotalCount, page.Page, page.PageSize));
        Assert.Equal([$"{word}-3"], page.Items.Select(c => c.Code));
        Assert.Equal(0, (await ReadDataAsync<PagedResult<CompanyResponse>>(await heba.GetAsync($"{Url}?search={word}&isActive=false"))).TotalCount);
        await ReadErrorAsync(await heba.GetAsync($"{Url}?pageSize=101"), HttpStatusCode.BadRequest);
        await ReadErrorAsync(await heba.GetAsync($"{Url}?page=two"), HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task UnknownCompany_Should_Be404()
    {
        var heba = await HebaAsync();

        await ReadErrorAsync(await heba.GetAsync($"{Url}/999999"), HttpStatusCode.NotFound);
        await ReadErrorAsync(await heba.PostAsync($"{Url}/999999/deactivate", null), HttpStatusCode.NotFound);
    }

    [Fact]   // row 10
    public async Task Company_Should_RememberWhoMadeItAndWhoChangedIt()
    {
        var login = await CreateLoginAsync(roles: [AppRole.HrAdmin, AppRole.Employee]);
        var employee = await CreateEmployeeAsync(login, "Heba Test");
        var withRecord = await SignInAsync(login);
        var withoutRecord = await HebaAsync();

        var one = await AddAsync(withRecord);
        var two = await AddAsync(withoutRecord);
        await PutAsync(withRecord, two, one.CompanyId);

        await using var context = Api.CreateContext();
        var savedOne = await context.Companies.SingleAsync(c => c.CompanyId == one.CompanyId);
        var savedTwo = await context.Companies.SingleAsync(c => c.CompanyId == two.CompanyId);
        Assert.Equal((employee.EmployeeId, null, null), (savedOne.CreatedBy, savedOne.UpdatedBy, savedOne.UpdatedAt));
        Assert.Equal((null, employee.EmployeeId), (savedTwo.CreatedBy, savedTwo.UpdatedBy));
        Assert.Equal(DateTime.UtcNow, savedTwo.UpdatedAt!.Value, TimeSpan.FromMinutes(1));
    }
}
