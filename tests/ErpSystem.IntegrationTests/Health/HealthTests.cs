#region
using System.Diagnostics;
using System.Net;
using System.Net.Sockets;
using ErpSystem.API.Helper;
using ErpSystem.Infrastructure.DBContext;
using ErpSystem.IntegrationTests.Setup;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
#endregion

namespace ErpSystem.IntegrationTests.Health;

[Collection(ApiCollection.Name)]
public class HealthTests
{
    private readonly ErpSystemApi _api;

    public HealthTests(ErpSystemApi api)
    {
        _api = api;
    }

    [Fact]
    public async Task Health_Should_BeHealthy_WithoutASignIn()
    {
        var response = await _api.CreateDevice().GetAsync("health");

        Assert.Equal((HttpStatusCode.OK, "Healthy"), (response.StatusCode, await response.Content.ReadAsStringAsync()));
    }

    // A server that takes the call and never answers is the slow case: without our limit it takes 15 seconds.
    [Fact]
    public async Task Health_Should_BeUnhealthy_AndQuick_WhenTheDatabaseDoesNotAnswer()
    {
        using var silentServer = new TcpListener(IPAddress.Loopback, 0);
        silentServer.Start();
        var port = ((IPEndPoint)silentServer.LocalEndpoint).Port;

        var services = new ServiceCollection();
        services.AddLogging();
        services.AddDbContext<ErpSystemDbContext>(options => options.UseSqlServer($"Server=127.0.0.1,{port};Database=Nothing;User Id=x;Password=x;TrustServerCertificate=True"));
        services.AddDatabaseHealthCheck();
        await using var provider = services.BuildServiceProvider();

        var watch = Stopwatch.StartNew();
        var report = await provider.GetRequiredService<HealthCheckService>().CheckHealthAsync();

        Assert.Equal(HealthStatus.Unhealthy, report.Status);
        Assert.InRange(watch.Elapsed.TotalSeconds, 0, 8);
    }
}
