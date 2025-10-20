using CoreV2.Application.Services;
using CoreV2.Infrastructure.Services;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace CoreV2.Infrastructure.Extensions
{
    public class ChatMessageJob : BackgroundService
    {
        private readonly ILogger<ChatMessageJob> _logger;
        private readonly IServiceProvider _serviceProvider;
        private readonly TimeSpan _interval = TimeSpan.FromSeconds(1);

        public ChatMessageJob(ILogger<ChatMessageJob> logger, IServiceProvider serviceProvider)
        {
            _logger = logger;
            _serviceProvider = serviceProvider;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            _logger.LogInformation("[JOB CHAT MESSAGE] Chat message processing service started");

            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    await ProcessChatMessagesAsync(stoppingToken);
                }
                catch (OperationCanceledException)
                {
                    _logger.LogInformation("[JOB CHAT MESSAGE] Chat message processing service is stopping");
                    break;
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "[JOB CHAT MESSAGE] Error occurred while processing chat messages");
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

            _logger.LogInformation("[JOB CHAT MESSAGE] Chat message processing service stopped");
        }

        private async Task ProcessChatMessagesAsync(CancellationToken cancellationToken)
        {
            try
            {
                using var scope = _serviceProvider.CreateScope();
                var chatMessageProcessor = scope.ServiceProvider.GetRequiredService<IChatMessageBatchProcessor>();
                
                await chatMessageProcessor.ProcessBatchAsync(cancellationToken);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "[JOB CHAT MESSAGE] Error in ProcessChatMessagesAsync");
                throw;
            }
        }

        public override async Task StopAsync(CancellationToken cancellationToken)
        {
            _logger.LogInformation("[JOB CHAT MESSAGE] Stopping chat message processing service");
            await base.StopAsync(cancellationToken);
        }
    }
} 