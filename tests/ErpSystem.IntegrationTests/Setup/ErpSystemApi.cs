#region
using System.Net;
using System.Security.Cryptography;
using ErpSystem.Infrastructure.DBContext;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
#endregion

namespace ErpSystem.IntegrationTests.Setup;

// The real API, running in memory with a real SQL Server behind it. One for all the test classes of the collection below.
public class ErpSystemApi : WebApplicationFactory<Program>, IAsyncLifetime
{
    private const string AddressHeader = "X-Test-Address";
    private static int _clients;
    private readonly string _connectionString = TestDatabase.GetConnectionString();

    // xUnit calls it once, before the first test.
    public async Task InitializeAsync()
    {
        // Not through the API: it can't start before the tables exist.
        await using var context = CreateContext();
        await context.Database.EnsureDeletedAsync();
        await context.Database.MigrateAsync();   // your own migrations, so they are tested too
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.UseSetting("ConnectionStrings:DefaultConnection", _connectionString);
        builder.UseSetting("Jwt:SigningKey", Convert.ToBase64String(RandomNumberGenerator.GetBytes(32)));   // a new key for each run
        builder.UseSetting("SeedAdmin:UserName", "first.admin");
        builder.UseSetting("SeedAdmin:Password", "Only4Tests" + Guid.NewGuid());

        builder.ConfigureServices(services =>
        {
            services.AddControllers().AddApplicationPart(typeof(ErpSystemApi).Assembly);   // finds ProbeController
            services.AddSingleton<IStartupFilter, TestAddressFilter>();
        });
    }

    // Each call is another device: its own cookies and its own network address, so one test can't use up the 40 tries of another.
    public HttpClient CreateDevice()
    {
        var client = CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = new Uri("https://localhost") });
        var number = Interlocked.Increment(ref _clients);
        client.DefaultRequestHeaders.Add(AddressHeader, $"10.0.{number / 250}.{number % 250 + 1}");
        return client;
    }

    // To prepare rows or to look at them, without passing through the API.
    public ErpSystemDbContext CreateContext()
    {
        return new ErpSystemDbContext(new DbContextOptionsBuilder<ErpSystemDbContext>().UseSqlServer(_connectionString).Options);
    }

    async Task IAsyncLifetime.DisposeAsync()
    {
        await using (var context = CreateContext())
            await context.Database.EnsureDeletedAsync();
        await base.DisposeAsync();
    }

    // In memory there is no network, so the address is empty. This gives each request the address of its device.
    private class TestAddressFilter : IStartupFilter
    {
        public Action<IApplicationBuilder> Configure(Action<IApplicationBuilder> next)
        {
            return app =>
            {
                app.Use(async (context, nextStep) =>
                {
                    if (IPAddress.TryParse(context.Request.Headers[AddressHeader], out var address))
                        context.Connection.RemoteIpAddress = address;
                    await nextStep();
                });
                next(app);
            };
        }
    }
}

// Test classes marked [Collection(ApiCollection.Name)] share one API and one database, and run one after the other.
[CollectionDefinition(Name)]
public class ApiCollection : ICollectionFixture<ErpSystemApi>
{
    public const string Name = "API";
}
