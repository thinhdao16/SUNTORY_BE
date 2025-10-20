using CoreV2.Domain.Models.Chat;

namespace CoreV2.Application.Services
{
    public interface IDocumentTranslationService
    {
        Task<string> GetDocumentTranslationAsync(DocumentTranslationRequestModel request, CancellationToken cancellationToken = default);
        IAsyncEnumerable<string> GetDocumentTranslationStreamAsync(DocumentTranslationRequestModel request, CancellationToken cancellationToken = default);
    }
} 