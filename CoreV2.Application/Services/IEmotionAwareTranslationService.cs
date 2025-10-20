using CoreV2.Domain.Models.Translation;

namespace CoreV2.Application.Services
{
    public interface IEmotionAwareTranslationService
    {
        Task<EmotionAwareTranslationResponseModel?> GetEmotionAwareTranslationAsync(EmotionAwareTranslationRequestModel request, CancellationToken cancellationToken = default);
        Task<TranslationChatResponseModel?> GetTranslationChatAsync(TranslationChatRequestModel request, CancellationToken cancellationToken = default);
    }
} 