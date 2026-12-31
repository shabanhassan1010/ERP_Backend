#region
using ErpSystem.Infrastructure.DBContext;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Diagnostics.HealthChecks;
#endregion

namespace ErpSystem.API.Helper;

// /health asks it: can we reach the database? A program that watches the server calls /health often, and tells you when the answer is not "Healthy".
// One object for the whole API (singleton), so all the callers share one attempt, and many calls can't fill a tired database with connections.
public class DatabaseHealthCheck : IHealthCheck
{
    // A database that hangs can keep us waiting for 15 seconds and more. We answer after 3, and the attempt ends by itself later.
    private static readonly TimeSpan Limit = TimeSpan.FromSeconds(3);

    private readonly IServiceScopeFactory _scopeFactory;
    private readonly object _lock = new();
    private Task<bool>? _attempt;

    public DatabaseHealthCheck(IServiceScopeFactory scopeFactory)
    {
        _scopeFactory = scopeFactory;
    }

    public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken)
    {
        Task<bool> attempt;
        lock (_lock)
        {
            if (_attempt is null || _attempt.IsCompleted)
                _attempt = Task.Run(CanConnectAsync, CancellationToken.None);   // not stopped when one caller goes away
            attempt = _attempt;
        }

        try
        {
            if (await attempt.WaitAsync(Limit, cancellationToken))
                return HealthCheckResult.Healthy();
        }
        catch (TimeoutException)
        {
            // No answer in time is also a "no".
        }
        return HealthCheckResult.Unhealthy("The database can't be reached.");   // only for the log. The page shows one word
    }

    private async Task<bool> CanConnectAsync()
    {
        // Its own DbContext, because the attempt can live longer than the request.
        await using var scope = _scopeFactory.CreateAsyncScope();
        var context = scope.ServiceProvider.GetRequiredService<ErpSystemDbContext>();
        return await context.Database.CanConnectAsync();   // opens a connection and runs SELECT 1. It reads no table
    }
}

public static class DatabaseHealthCheckExtensions
{
    public static IServiceCollection AddDatabaseHealthCheck(this IServiceCollection services)
    {
        services.AddSingleton<DatabaseHealthCheck>();
        services.AddHealthChecks().AddCheck<DatabaseHealthCheck>("database");
        return services;
    }
}
