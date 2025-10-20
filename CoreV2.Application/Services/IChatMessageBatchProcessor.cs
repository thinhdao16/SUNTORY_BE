using CoreV2.Domain.Constants;
using Hangfire;

namespace CoreV2.Application.Services
{
    public interface IChatMessageBatchProcessor
    {
        Task ProcessBatchAsync(CancellationToken cancellationToken = default);
    }
}