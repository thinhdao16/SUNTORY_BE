using CoreV2.Application.Features.ChatBot.Commands;

namespace CoreV2.Application.Services
{
    public interface IChatAgentService
    {
        Task<string> GetChatAgentResponseAsync(ChatAgentRequestModel request, CancellationToken cancellationToken = default);
        IAsyncEnumerable<string> GetChatAgentStreamAsync(ChatAgentRequestModel request, CancellationToken cancellationToken = default);
    }
} 