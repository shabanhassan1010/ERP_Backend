#region
using ErpSystem.API.Controllers;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;
#endregion

namespace ErpSystem.IntegrationTests.Setup;

// The tests delete their database and make it again at every run. So they never go to the server of the API by themselves:
// that can be a company server with live databases on it.
public static class TestDatabase
{
    // Never read from a setting, so a wrong setting can't make the tests delete another database.
    private const string Name = "ErpSystem_IntegrationTests";

    // LocalDB: the small SQL Server that Visual Studio installs. It runs on this PC only and needs no password.
    private const string LocalServer = @"Server=(localdb)\MSSQLLocalDB;Integrated Security=True;TrustServerCertificate=True;Connect Timeout=60";

    public static string GetConnectionString()
    {
        // User-secrets on your PC, an environment variable anywhere else.
        var configuration = new ConfigurationBuilder()
            .AddUserSecrets(typeof(AuthController).Assembly, optional: true)
            .AddEnvironmentVariables()
            .Build();

        return Choose(configuration.GetConnectionString("TestConnection"), configuration.GetConnectionString("DefaultConnection"));
    }

    // TestConnection is optional: only for a PC without LocalDB.
    public static string Choose(string? testConnection, string? apiConnection)
    {
        var test = new SqlConnectionStringBuilder(string.IsNullOrWhiteSpace(testConnection) ? LocalServer : testConnection);

        if (!IsThisPc(test.DataSource) && !string.IsNullOrWhiteSpace(apiConnection)
            && ServerOf(test.DataSource) == ServerOf(new SqlConnectionStringBuilder(apiConnection).DataSource))
            throw new InvalidOperationException("The setting 'ConnectionStrings:TestConnection' points to the server that the API uses. The tests delete a database, so give them a SQL Server of their own, or remove the setting to use LocalDB.");

        test.InitialCatalog = Name;
        test.AttachDBFilename = string.Empty;
        return test.ConnectionString;
    }

    #region Private Methods
    // "tcp:server\instance,1433" gives "server"
    private static string ServerOf(string dataSource)
    {
        var server = dataSource.Trim().ToLowerInvariant();
        if (server.StartsWith("tcp:"))
            server = server[4..];
        return server.Split('\\', ',')[0].Trim();
    }

    private static bool IsThisPc(string dataSource)
    {
        return ServerOf(dataSource) is "." or "(local)" or "(localdb)" or "localhost" or "127.0.0.1" or "::1"
            || ServerOf(dataSource) == Environment.MachineName.ToLowerInvariant();
    }
    #endregion
}
