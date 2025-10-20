using CoreV2.Application.Services;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Hangfire;

namespace CoreV2.Infrastructure.ScheduledJobs
{
    public class LastReadMessageSyncJob : BackgroundService
    {
        private readonly ILogger<LastReadMessageSyncJob> _logger;
        private readonly IServiceProvider _serviceProvider;
        private readonly TimeSpan _interval = TimeSpan.FromSeconds(3);

        public LastReadMessageSyncJob(ILogger<LastReadMessageSyncJob> logger, IServiceProvider serviceProvider)
        {
            _logger = logger;
            _serviceProvider = serviceProvider;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            _logger.LogInformation("[JOB LAST READ MESSAGE SYNC] Last read message sync service started");

            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    await SyncLastReadMessagesAsync(stoppingToken);
                }
                catch (OperationCanceledException)
                {
                    _logger.LogInformation("[JOB LAST READ MESSAGE SYNC] Last read message sync service is stopping");
                    break;
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "[JOB LAST READ MESSAGE SYNC] Error occurred while syncing last read messages");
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

            _logger.LogInformation("[JOB LAST READ MESSAGE SYNC] Last read message sync service stopped");
        }

        private async Task SyncLastReadMessagesAsync(CancellationToken cancellationToken)
        {
            try
            {
                using var scope = _serviceProvider.CreateScope();
                var lastReadMessageSyncService = scope.ServiceProvider.GetRequiredService<ILastReadMessageSyncService>();

                //_logger.LogInformation("[JOB LAST READ MESSAGE SYNC] Starting last read message sync from Redis to Database");
                
                var success = await lastReadMessageSyncService.SyncLastReadMessagesFromRedisToDatabaseAsync(cancellationToken);
                
                if (success)
                {
                    // _logger.LogInformation("[JOB LAST READ MESSAGE SYNC] Successfully synced last read messages from Redis to Database");
                }
                else
                {
                    _logger.LogWarning("[JOB LAST READ MESSAGE SYNC] Failed to sync last read messages from Redis to Database");
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "[JOB LAST READ MESSAGE SYNC] Error in SyncLastReadMessagesAsync");
            }
        }
    }
} 