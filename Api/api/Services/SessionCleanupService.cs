using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using GunsApi.Security;

namespace GunsApi.Services
{
    /// <summary>
    /// Background service that periodically sweeps expired sessions from
    /// InMemorySessionService and removes orphaned device entries,
    /// producing automatic server-side "auto-logout" for idle/expired users.
    /// </summary>
    public class SessionCleanupService : BackgroundService
    {
        private readonly ISessionService _sessionService;
        private readonly IRefreshTokenStore _refreshTokenStore;
        private readonly ILogger<SessionCleanupService> _logger;
        private readonly TimeSpan _interval = TimeSpan.FromMinutes(5);

        public SessionCleanupService(
            ISessionService sessionService,
            IRefreshTokenStore refreshTokenStore,
            ILogger<SessionCleanupService> logger)
        {
            _sessionService = sessionService;
            _refreshTokenStore = refreshTokenStore;
            _logger = logger;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            _logger.LogInformation("Session cleanup service started.");

            while (!stoppingToken.IsCancellationRequested)
            {
                await Task.Delay(_interval, stoppingToken);

                // Delegate expired-token purge to the session service
                if (_sessionService is InMemorySessionService inMemory)
                {
                    int removed = inMemory.PurgeExpiredSessions();
                    if (removed > 0)
                        _logger.LogInformation("Session cleanup: removed {Count} expired session(s).", removed);
                }
            }

            _logger.LogInformation("Session cleanup service stopped.");
        }
    }
}
