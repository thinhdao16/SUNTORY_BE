using CoreV2.Domain.Models.Chat;

namespace CoreV2.Application.Services
{
    public interface IHealthAnalysisSupportService
    {
        Task<string> GetHealthAnalysisAsync(HealthAnalysisSupportRequestModel request, CancellationToken cancellationToken = default);
        IAsyncEnumerable<string> GetHealthAnalysisStreamAsync(HealthAnalysisSupportRequestModel request, CancellationToken cancellationToken = default);
    }
} 