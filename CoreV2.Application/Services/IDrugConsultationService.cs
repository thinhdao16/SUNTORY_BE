using CoreV2.Domain.Models.Chat;

namespace CoreV2.Application.Services
{
    public interface IDrugConsultationService
    {
        Task<string> GetDrugConsultationAsync(DrugConsultationRequestModel request, CancellationToken cancellationToken = default);
        IAsyncEnumerable<string> GetDrugConsultationStreamAsync(DrugConsultationRequestModel request, CancellationToken cancellationToken = default);
    }
} 