using ErpSystem.Application.Interfaces;

namespace ErpSystem.API.Services;

// Works by itself in the background: when the API starts, then once a day. Deletes the refresh tokens of old sessions, so the table stays small.
public class RefreshTokenCleanupService : BackgroundService
{
    // A session lives 12 hours at most, so nothing here is in use. The rest of the week is to recognise a stolen token that comes back.
    private static readonly TimeSpan KeepFor = TimeSpan.FromDays(7);

    #region Fields
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly TimeProvider _timeProvider;
    private readonly ILogger<RefreshTokenCleanupService> _logger;
    #endregion

    #region Constructor
    public RefreshTokenCleanupService(IServiceScopeFactory scopeFactory, TimeProvider timeProvider, ILogger<RefreshTokenCleanupService> logger)
    {
        _scopeFactory = scopeFactory;
        _timeProvider = timeProvider;
        _logger = logger;
    }
    #endregion

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromDays(1), _timeProvider);
        do
        {
            try
            {
                await CleanAsync(stoppingToken);
            }
            catch (Exception exception) when (!stoppingToken.IsCancellationRequested)
            {
                // Without this catch, one bad night of the database would stop the whole API. We try again tomorrow.
                _logger.LogError(exception, "The cleanup of old refresh tokens failed.");
            }
        }
        while (await timer.WaitForNextTickAsync(stoppingToken));
    }

    public async Task CleanAsync(CancellationToken cancellationToken)
    {
        // This class lives as long as the API, but a DbContext lives for one piece of work. So we open a scope for it.
        using var scope = _scopeFactory.CreateScope();
        var unitOfWork = scope.ServiceProvider.GetRequiredService<IUnitOfWork>();

        var before = _timeProvider.GetUtcNow().UtcDateTime - KeepFor;
        var count = await unitOfWork.RefreshTokens.DeleteOlderThanAsync(before, cancellationToken);
        _logger.LogInformation("Deleted {Count} old refresh tokens.", count);
    }
}
