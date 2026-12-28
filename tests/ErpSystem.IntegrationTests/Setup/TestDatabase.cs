#region
using ErpSystem.API.Controllers;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;
#endregion

namespace ErpSystem.IntegrationTests.Setup;

// The tests use their own database on your SQL Server. It is deleted and made again at every run, so its name is written here and never read from a setting.
public static class TestDatabase
{
    private const string Name = "ErpSystem_IntegrationTests";

    public static string GetConnectionString()
    {
        // The same place as the API: user-secrets on your PC, an environment variable anywhere else. So there is nothing new to set.
        var configuration = new ConfigurationBuilder()
            .AddUserSecrets(typeof(AuthController).Assembly, optional: true)
            .AddEnvironmentVariables()
            .Build();

        var apiConnection = configuration.GetConnectionString("DefaultConnection")
            ?? throw new InvalidOperationException("The tests need the setting 'ConnectionStrings:DefaultConnection', the same one that the API uses.");

        // The server and the sign-in stay. Only the database name changes, so your real data is never touched.
        return new SqlConnectionStringBuilder(apiConnection) { InitialCatalog = Name, AttachDBFilename = string.Empty }.ConnectionString;
    }
}
