using Microsoft.Data.SqlClient;

namespace ErpSystem.IntegrationTests.Setup;

// These need no database. They protect the servers of the company from the other tests.
public class TestDatabaseTests
{
    private const string Company = "Server=company-sql;Database=ErpSystem;User Id=someone;Password=x";

    [Fact]
    public void Tests_Should_UseLocalDb_And_NotTheServerOfTheApi()
    {
        var connection = new SqlConnectionStringBuilder(TestDatabase.Choose(null, Company));

        Assert.Equal((@"(localdb)\MSSQLLocalDB", "ErpSystem_IntegrationTests"), (connection.DataSource, connection.InitialCatalog));
    }

    [Theory]
    [InlineData("Server=company-sql;Database=Live;User Id=someone;Password=x")]
    [InlineData("Server=tcp:COMPANY-SQL,1433;Database=Live;User Id=someone;Password=x")]
    [InlineData(@"Server=company-sql\OTHER;Database=Live;User Id=someone;Password=x")]
    public void Tests_Should_RefuseTheServerOfTheApi(string testConnection)
    {
        Assert.Throws<InvalidOperationException>(() => TestDatabase.Choose(testConnection, Company));
    }

    [Fact]
    public void Tests_Should_NeverUseTheDatabaseOfTheSetting()
    {
        var connection = new SqlConnectionStringBuilder(TestDatabase.Choose("Server=localhost;Database=Live;Integrated Security=True", "Server=localhost;Database=Live"));

        Assert.Equal("ErpSystem_IntegrationTests", connection.InitialCatalog);
    }
}
