#region
using System.Net;
using System.Text;
using ErpSystem.Domain.Enums;
using ErpSystem.IntegrationTests.Setup;
#endregion

namespace ErpSystem.IntegrationTests.Errors;

// Every refused request must carry a message, or the screen has nothing to show the user.
[Collection(ApiCollection.Name)]
public class ErrorAnswerTests : ApiTestBase
{
    public ErrorAnswerTests(ErpSystemApi api) : base(api)
    {
    }

    [Theory]
    [InlineData("GET", "api/v1/nothing-here", null, HttpStatusCode.NotFound)]
    [InlineData("GET", "api/v1/companies/abc", null, HttpStatusCode.NotFound)]              // a word where the id must be
    [InlineData("GET", "api/v1/companies/999999", null, HttpStatusCode.NotFound)]
    [InlineData("GET", "api/v1/companies?page=two", null, HttpStatusCode.BadRequest)]
    [InlineData("DELETE", "api/v1/companies/1", null, HttpStatusCode.MethodNotAllowed)]      // there is no delete
    [InlineData("POST", "api/v1/companies", "text/plain", HttpStatusCode.UnsupportedMediaType)]
    [InlineData("POST", "api/v1/companies", "application/json", HttpStatusCode.BadRequest)]  // broken JSON
    [InlineData("GET", ProbeController.AdminOnly, null, HttpStatusCode.Forbidden)]
    [InlineData("GET", ProbeController.TooLarge, null, HttpStatusCode.RequestEntityTooLarge)]
    [InlineData("GET", ProbeController.Broken, null, HttpStatusCode.InternalServerError)]
    public async Task EveryError_Should_HaveAMessage(string method, string url, string? contentType, HttpStatusCode expected)
    {
        var heba = await SignInAsync(await CreateLoginAsync(roles: AppRole.HrAdmin));
        using var request = new HttpRequestMessage(new HttpMethod(method), url);
        if (contentType is not null)
            request.Content = new StringContent("{ broken", Encoding.UTF8, contentType);

        var error = await ReadErrorAsync(await heba.SendAsync(request), expected);

        Assert.False(error.Success);
        Assert.NotEmpty(error.Message);
        Assert.DoesNotContain("secret", error.Message);   // the details of our own faults stay in the log
    }

    [Fact]
    public async Task NotSignedIn_Should_HaveAMessage_AlsoForAnUnknownAddress()
    {
        var device = Api.CreateDevice();

        Assert.NotEmpty((await ReadErrorAsync(await device.GetAsync("api/v1/companies"), HttpStatusCode.Unauthorized)).Message);
        Assert.NotEmpty((await ReadErrorAsync(await device.GetAsync("api/v1/nothing-here"), HttpStatusCode.Unauthorized)).Message);
    }
}
