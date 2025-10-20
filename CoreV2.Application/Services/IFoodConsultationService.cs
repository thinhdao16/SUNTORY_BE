using CoreV2.Domain.Models.Chat;

namespace CoreV2.Application.Services
{
    public interface IFoodConsultationService
    {
        Task<string> GetFoodConsultationAsync(FoodConsultationRequestModel request, CancellationToken cancellationToken = default);
        IAsyncEnumerable<string> GetFoodConsultationStreamAsync(FoodConsultationRequestModel request, CancellationToken cancellationToken = default);
    }
} 