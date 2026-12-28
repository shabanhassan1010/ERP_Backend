#region
using ErpSystem.Domain.Identity;
using ErpSystem.Infrastructure;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
#endregion

namespace ErpSystem.IntegrationTests.Identity;

// Checks the password rules with the real settings of the API. No database is needed.
public class PasswordRulesTests
{
    [Theory]
    [InlineData("Blue7River", null)]                       // null = accepted
    [InlineData("Blue7", "PasswordTooShort")]
    [InlineData("blue7river", "PasswordRequiresUpper")]
    [InlineData("BlueRiver", "PasswordRequiresDigit")]
    [InlineData("Password1", "PasswordTooCommon")]
    [InlineData("Password@123", "PasswordTooCommon")]
    [InlineData("MyMona.Ali2026", "PasswordContainsUserName")]
    public async Task ValidatePassword_Should_FollowTheRules(string password, string? expectedError)
    {
        // Arrange
        await using var provider = CreateServices();
        using var scope = provider.CreateScope();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var user = new ApplicationUser { UserName = "mona.ali" };

        // Act: every rule that Identity runs when a password is chosen
        var errors = new List<string>();
        foreach (var validator in userManager.PasswordValidators)
        {
            var result = await validator.ValidateAsync(userManager, user, password);
            errors.AddRange(result.Errors.Select(e => e.Code));
        }

        // Assert
        if (expectedError is null)
            Assert.Empty(errors);
        else
            Assert.Equal([expectedError], errors);
    }

    #region Private Methods
    private static ServiceProvider CreateServices()
    {
        // Placeholders: these tests never open the database and never make a token.
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> 
            {
                ["ConnectionStrings:DefaultConnection"] = "Server=not-used",
                ["Jwt:SigningKey"] = Convert.ToBase64String(new byte[32])
            })
            .Build();

        var services = new ServiceCollection();
        services.AddLogging();
        services.AddSingleton<IConfiguration>(configuration);
        services.AddInfrastructureDependencies(configuration);
        return services.BuildServiceProvider();
    }
    #endregion
}
