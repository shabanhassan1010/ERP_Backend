#region
using ErpSystem.Domain.Identity;
using ErpSystem.Infrastructure.DBContext;
using ErpSystem.Infrastructure.Security;
using ErpSystem.Infrastructure.Seed;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
#endregion

namespace ErpSystem.Infrastructure;

public static class ModuleInfrastructureDependencies
{
    public static IServiceCollection AddInfrastructureDependencies(this IServiceCollection services, IConfiguration configuration)
    {
        #region Connection string
        // Kept in user-secrets, never in appsettings.json, so it can't reach git.
        var connectionString = configuration.GetConnectionString("DefaultConnection");
        if (string.IsNullOrEmpty(connectionString))
            throw new InvalidOperationException("Connection string 'DefaultConnection' is missing. Run: dotnet user-secrets set \"ConnectionStrings:DefaultConnection\" \"<value>\"");

        services.AddDbContext<ErpSystemDbContext>(options => options.UseSqlServer(connectionString));
        #endregion

        #region Identity
        // AddIdentityCore, not AddIdentity: we need the users and roles only. AddIdentity also adds cookie sign-in, and we use tokens.
        services.AddIdentityCore<ApplicationUser>(options =>
            {
                options.Password.RequiredLength = 8;
                options.Password.RequireUppercase = true;
                options.Password.RequireDigit = true;
                options.Password.RequireLowercase = false;         // true by default
                options.Password.RequireNonAlphanumeric = false;   // true by default
            })
            .AddRoles<IdentityRole<Guid>>()
            .AddEntityFrameworkStores<ErpSystemDbContext>()        // saves the users with our DbContext
            .AddPasswordValidator<CommonPasswordValidator>();      // common passwords, and the user name inside the password

        // How many times the password is hashed. More = slower to guess if the database is stolen. The default is 100,000.
        services.Configure<PasswordHasherOptions>(options => options.IterationCount = 220_000);

        services.AddScoped<FirstSystemAdminSeeder>();
        #endregion

        return services;
    }
}
