#region
using ErpSystem.Application.Interfaces;
using ErpSystem.Application.Interfaces.IRepository;
using ErpSystem.Domain.Identity;
using ErpSystem.Infrastructure.DBContext;
using ErpSystem.Infrastructure.Repositories;
using ErpSystem.Infrastructure.Security;
using ErpSystem.Infrastructure.Seed;
using ErpSystem.Infrastructure.Service;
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

                options.Lockout.MaxFailedAccessAttempts = 5;                        // 5 wrong passwords in a row
                options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(5);   // then no sign-in for 5 minutes
            })
            .AddRoles<IdentityRole<Guid>>()
            .AddEntityFrameworkStores<ErpSystemDbContext>()        // saves the users with our DbContext
            .AddPasswordValidator<CommonPasswordValidator>();      // common passwords, and the user name inside the password

        // How many times the password is hashed. More = slower to guess if the database is stolen. The default is 100,000.
        services.Configure<PasswordHasherOptions>(options => options.IterationCount = 220_000);

        services.AddScoped<FirstSystemAdminSeeder>();
        #endregion

        #region Tokens
        // The key signs the tokens: whoever has it can make a token for any person. So it is a secret, like the connection string.
        var jwtSection = configuration.GetSection(JwtSettings.SectionName);
        var jwtSettings = jwtSection.Get<JwtSettings>() ?? new JwtSettings();
        if (!jwtSettings.HasGoodSigningKey())
            throw new InvalidOperationException("The setting 'Jwt:SigningKey' is missing or too short. It must be at least 32 random bytes in Base64. Add it to user-secrets on your PC, or to the environment variables on the server.");

        services.Configure<JwtSettings>(jwtSection);
        services.AddScoped<ITokenService, TokenService>();
        services.AddSingleton(TimeProvider.System);   // the clock. Classes ask for TimeProvider, so tests can give them another one
        #endregion

        #region Repositories
        services.AddScoped<IUserRepository, UserRepository>();
        services.AddScoped<IRefreshTokenRepository, RefreshTokenRepository>();
        services.AddScoped<ICompanyRepository, CompanyRepository>();
        services.AddScoped<IBranchRepository, BranchRepository>();
        services.AddScoped<IDepartmentRepository, DepartmentRepository>();
        services.AddScoped<IJobTitleRepository, JobTitleRepository>();
        services.AddScoped<IEmployeeRepository, EmployeeRepository>();
        services.AddScoped<INotificationRepository, NotificationRepository>();
        services.AddScoped<ITeamRepository, TeamRepository>();
        services.AddScoped<IWorkDomainRepository, WorkDomainRepository>();
        services.AddScoped<IDashboardRepository, DashboardRepository>();
        services.AddScoped<IUnitOfWork, UnitOfWork>();
        #endregion

        return services;
    }
}
