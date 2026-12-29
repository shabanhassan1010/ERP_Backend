#region
using System.Net;
using System.Net.Http.Json;
using ErpSystem.Application.Common.Models;
using ErpSystem.Application.Features.JobTitles.DTOs;
using ErpSystem.Domain.Enums;
using ErpSystem.IntegrationTests.Setup;
using Microsoft.EntityFrameworkCore;
#endregion

namespace ErpSystem.IntegrationTests.Organisation;

// HR-01, job titles. The row numbers are those of the table in 02-HR.md.
[Collection(ApiCollection.Name)]
public class JobTitleTests : ApiTestBase
{
    private const string Url = "api/v1/job-titles";

    public JobTitleTests(ErpSystemApi api) : base(api)
    {
    }

    #region Helpers
    private async Task<HttpClient> HebaAsync() => await SignInAsync(await CreateLoginAsync(roles: AppRole.HrAdmin));
    private static string NewName() => "Title " + Guid.NewGuid().ToString("N")[..12];

    private static async Task<JobTitleResponse> AddAsync(HttpClient heba, string positionLevel = "Employee")
    {
        return await ReadDataAsync<JobTitleResponse>(await heba.PostAsJsonAsync(Url, new { nameEn = NewName(), positionLevel }), HttpStatusCode.Created);
    }
    #endregion

    [Fact]   // rows 21 and 22
    public async Task Create_Should_SaveThePosition_AndUseANameOnce()
    {
        var heba = await HebaAsync();
        var name = NewName();

        var response = await heba.PostAsJsonAsync(Url, new { nameEn = name, positionLevel = "Supervisor" });

        Assert.Contains("\"positionLevel\":\"Supervisor\"", await response.Content.ReadAsStringAsync());   // the word, not the number
        Assert.Equal(PositionLevel.Supervisor, (await ReadDataAsync<JobTitleResponse>(response, HttpStatusCode.Created)).PositionLevel);
        await ReadErrorAsync(await heba.PostAsJsonAsync(Url, new { nameEn = name.ToUpper(), positionLevel = "Employee" }), HttpStatusCode.Conflict);
        Assert.Equal(1, (await ReadDataAsync<PagedResult<JobTitleResponse>>(await heba.GetAsync($"{Url}?search={name}"))).TotalCount);
    }

    [Fact]
    public async Task Create_Should_Refuse_When_PositionIsMissingOrUnknown()
    {
        var heba = await HebaAsync();

        var error = await ReadErrorAsync(await heba.PostAsJsonAsync(Url, new { nameEn = NewName() }), HttpStatusCode.BadRequest);
        Assert.Equal(["positionLevel"], error.Errors!.Keys);
        await ReadErrorAsync(await heba.PostAsJsonAsync(Url, new { nameEn = NewName(), positionLevel = 5 }), HttpStatusCode.BadRequest);
        await ReadErrorAsync(await heba.PostAsJsonAsync(Url, new { nameEn = NewName(), positionLevel = "Boss" }), HttpStatusCode.BadRequest);
    }

    [Fact]   // row 23
    public async Task UsedJobTitle_Should_KeepItsPosition_AndStayActive()
    {
        var heba = await HebaAsync();
        var employee = await CreateEmployeeAsync(await CreateLoginAsync(), "Owner Test");
        var url = $"{Url}/{employee.JobTitleId}";
        var name = NewName();

        await ReadErrorAsync(await heba.PutAsJsonAsync(url, new { nameEn = name, positionLevel = "Manager" }), HttpStatusCode.UnprocessableEntity);
        await ReadErrorAsync(await heba.PostAsync(url + "/deactivate", null), HttpStatusCode.UnprocessableEntity);
        Assert.Equal(name, (await ReadDataAsync<JobTitleResponse>(await heba.PutAsJsonAsync(url, new { nameEn = name, positionLevel = "Owner" }))).NameEn);   // the name may change

        // The employee left: the title can stop, but its position is still part of the history.
        await using var context = Api.CreateContext();
        await context.Employees.Where(e => e.EmployeeId == employee.EmployeeId).ExecuteUpdateAsync(update => update.SetProperty(e => e.IsActive, false));
        await ReadErrorAsync(await heba.PutAsJsonAsync(url, new { nameEn = name, positionLevel = "Manager" }), HttpStatusCode.UnprocessableEntity);
        Assert.False((await ReadDataAsync<JobTitleResponse>(await heba.PostAsync(url + "/deactivate", null))).IsActive);
    }

    [Fact]
    public async Task UnusedJobTitle_Should_ChangeItsPosition_StopAndStartAgain()
    {
        var heba = await HebaAsync();
        var title = await AddAsync(heba);
        var url = $"{Url}/{title.JobTitleId}";

        Assert.Equal(PositionLevel.Manager, (await ReadDataAsync<JobTitleResponse>(await heba.PutAsJsonAsync(url, new { title.NameEn, positionLevel = "Manager" }))).PositionLevel);
        Assert.False((await ReadDataAsync<JobTitleResponse>(await heba.PostAsync(url + "/deactivate", null))).IsActive);
        Assert.True((await ReadDataAsync<JobTitleResponse>(await heba.PostAsync(url + "/activate", null))).IsActive);
        await ReadErrorAsync(await heba.GetAsync($"{Url}/999999"), HttpStatusCode.NotFound);
    }
}
