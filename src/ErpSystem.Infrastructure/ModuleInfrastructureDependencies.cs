#region
using ErpSystem.Infrastructure.DBContext;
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

        return services;
    }
}
