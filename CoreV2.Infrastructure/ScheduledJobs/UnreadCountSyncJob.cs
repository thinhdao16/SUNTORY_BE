using CoreV2.Application.Services;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Hangfire;

namespace CoreV2.Infrastructure.ScheduledJobs
{
    public class UnreadCountSyncJob : BackgroundService
    {
        private readonly ILogger<UnreadCountSyncJob> _logger;
        private readonly IServiceProvider _serviceProvider;
        private readonly TimeSpan _interval = TimeSpan.FromSeconds(3);

        public UnreadCountSyncJob(ILogger<UnreadCountSyncJob> logger, IServiceProvider serviceProvider)
        {
            _logger = logger;
            _serviceProvider = serviceProvider;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            _logger.LogInformation("[JOB UNREAD COUNT SYNC] Unread count sync service started");

            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    await SyncUnreadCountsAsync(stoppingToken);
                }
                catch (OperationCanceledException)
                {
                    _logger.LogInformation("[JOB UNREAD COUNT SYNC] Unread count sync service is stopping");
                    break;
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "[JOB UNREAD COUNT SYNC] Error occurred while syncing unread counts");
                }

                try
                {
                    await Task.Delay(_interval, stoppingToken); 
                }
                catch (OperationCanceledException)
                {
                    break;
                }
            }

            _logger.LogInformation("[JOB UNREAD COUNT SYNC] Unread count sync service stopped");
        }

        private async Task SyncUnreadCountsAsync(CancellationToken cancellationToken)
        {
            try
            {
                using var scope = _serviceProvider.CreateScope();
                var unreadCountSyncService = scope.ServiceProvider.GetRequiredService<IUnreadCountSyncService>();

                //_logger.LogInformation("[JOB UNREAD COUNT SYNC] Starting unread count sync from Redis to Database");
                
                var success = await unreadCountSyncService.SyncUnreadCountsFromRedisToDatabaseAsync(cancellationToken);
                
                if (success)
                {
                    //_logger.LogInformation("[JOB UNREAD COUNT SYNC] Successfully synced unread counts from Redis to Database");
                }
                else
                {
                    _logger.LogWarning("[JOB UNREAD COUNT SYNC] Failed to sync unread counts from Redis to Database");
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "[JOB UNREAD COUNT SYNC] Error in SyncUnreadCountsAsync");
            }
        }
    }
} 