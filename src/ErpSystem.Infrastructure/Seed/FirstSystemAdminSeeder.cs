#region
using ErpSystem.Domain.Enums;
using ErpSystem.Domain.Identity;
using ErpSystem.Infrastructure.DBContext;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
#endregion

namespace ErpSystem.Infrastructure.Seed;

// LG-01: an empty system has nobody who can sign in, so the API creates one SystemAdmin when it starts.
public class FirstSystemAdminSeeder
{
    #region Fields
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly ErpSystemDbContext _context;
    private readonly IConfiguration _configuration;
    private readonly ILogger<FirstSystemAdminSeeder> _logger;
    #endregion

    #region Constructor
    public FirstSystemAdminSeeder(UserManager<ApplicationUser> userManager, ErpSystemDbContext context,
                                  IConfiguration configuration, ILogger<FirstSystemAdminSeeder> logger)
    {
        _userManager = userManager;
        _context = context;
        _configuration = configuration;
        _logger = logger;
    }
    #endregion

    public async Task SeedAsync()
    {
        // 1. Somebody is already SystemAdmin: do nothing. The settings are not read, so they can be deleted after the first start.
        var admins = await _userManager.GetUsersInRoleAsync(nameof(AppRole.SystemAdmin));
        if (admins.Count > 0)
            return;

        // 2. The user name and the password come from the settings, never from the code.
        var userName = ReadSetting("SeedAdmin:UserName");
        var password = ReadSetting("SeedAdmin:Password");

        var admin = new ApplicationUser
        {
            UserName = userName,
            MustChangePassword = true   // whoever wrote the setting knows this password, so it is only for the first sign-in
        };

        // 3. Two saves: the login, then its role. The transaction keeps both or none, so there is never a login without a role.
        await using var transaction = await _context.Database.BeginTransactionAsync();

        // CreateAsync checks the password rules, then saves the hash of the password.
        ThrowIfFailed(await _userManager.CreateAsync(admin, password));
        ThrowIfFailed(await _userManager.AddToRoleAsync(admin, nameof(AppRole.SystemAdmin)));

        await transaction.CommitAsync();

        // The user name only. A password is never written to the log.
        _logger.LogInformation("The first SystemAdmin was created: {UserName}", userName);
    }

    #region Private Methods
    private string ReadSetting(string key)
    {
        var value = _configuration[key];
        if (string.IsNullOrWhiteSpace(value))
            throw new InvalidOperationException($"There is no SystemAdmin yet and the setting '{key}' is missing. Add it to user-secrets on your PC, or to the environment variables on the server.");

        return value;
    }

    // Identity returns its errors instead of throwing them. Throwing stops the API, and the transaction is cancelled.
    private static void ThrowIfFailed(IdentityResult result)
    {
        if (!result.Succeeded)
            throw new InvalidOperationException("The first SystemAdmin was not created: " + string.Join(" ", result.Errors.Select(e => e.Description)));
    }
    #endregion
}