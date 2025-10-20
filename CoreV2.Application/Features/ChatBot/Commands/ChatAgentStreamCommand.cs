using CoreV2.Application.Services;
using CoreV2.Application.Repositories;
using CoreV2.Application.Repositories.Base;
using CoreV2.Domain.Models.Chat;
using CoreV2.Domain.Constants;
using MediatR;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using CoreV2.Domain.Entities;
using CoreV2.Domain.Models.Organization;
using CoreV2.Domain.Models.Common;
using CoreV2.Application.Helpers;
using CoreV2.Application.Models.Common;

namespace CoreV2.Application.Features.ChatBot.Commands
{
    public class ChatAgentStreamCommand : IRequest<IAsyncEnumerable<string>>
    {
        public string UserMessage { get; set; } = string.Empty;
        public List<MediaCreateChatModel>? Files { get; set; }
        public ulong UserId { get; set; }
        public string Language { get; set; }
        public ChatInfo? ChatInfo { get; set; }

        public class ChatAgentStreamCommandHandler : IRequestHandler<ChatAgentStreamCommand, IAsyncEnumerable<string>>
        {
            private readonly IChatAgentService _chatAgentService;
            private readonly IChatInfoRepository _chatInfoRepository;
            private readonly IUnitOfWork _unitOfWork;
            private readonly Config _config;
            private readonly ILogger<ChatAgentStreamCommandHandler> _logger;
            private readonly ISessionService _sessionService;
            private readonly IOptions<LLMConfiguration> _llmConfig;
            private readonly UrlHelper _urlHelper;

            public ChatAgentStreamCommandHandler(
                IChatAgentService chatAgentService,
                IChatInfoRepository chatInfoRepository,
                IUnitOfWork unitOfWork,
                IOptions<Config> config,
                ISessionService sessionService,
                ILogger<ChatAgentStreamCommandHandler> logger,
                IOptions<LLMConfiguration> llmConfig,
                UrlHelper urlHelper)
            {
                _chatAgentService = chatAgentService;
                _chatInfoRepository = chatInfoRepository;
                _unitOfWork = unitOfWork;
                _config = config.Value;
                _logger = logger;
                _sessionService = sessionService;
                _llmConfig = llmConfig;
                _urlHelper = urlHelper;
            }

            public async Task<IAsyncEnumerable<string>> Handle(ChatAgentStreamCommand request, CancellationToken cancellationToken)
            {
                try
                {
                    var chatAgentRequest = await CreateChatAgentRequestAsync(request, cancellationToken);
                    var streamResults = _chatAgentService.GetChatAgentStreamAsync(chatAgentRequest, cancellationToken);
                    
                    return streamResults;
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Error processing Chat Agent stream request for user {UserId}", request.UserId);
                    return CreateErrorStream("An error occurred while processing the chat request. Please try again later.");
                }
            }

            private async IAsyncEnumerable<string> CreateErrorStream(string errorMessage)
            {
                yield return errorMessage;
            }

            private async Task<ChatAgentRequestModel> CreateChatAgentRequestAsync(ChatAgentStreamCommand command, CancellationToken cancellationToken)
            {
                string sessionId = "4856434e-ae34-4afd-bd42-e8ebebab78d6"; // Default fallback

                if (command.ChatInfo != null)
                {
                    if (!string.IsNullOrEmpty(command.ChatInfo.SessionChatId))
                    {
                        sessionId = command.ChatInfo.SessionChatId;
                    }
                    else
                    {
                        // Tạo session mới và cập nhật vào ChatInfo
                        sessionId = await _sessionService.CreateNewSessionAsync(command.ChatInfo.Code, cancellationToken);
                        if (!string.IsNullOrEmpty(sessionId))
                        {
                            command.ChatInfo.SessionChatId = sessionId;
                            command.ChatInfo.UpdateDate = DateTime.Now;
                            command.ChatInfo.UpdateUser = command.UserId;

                            // Update ChatInfo với SessionChatId mới
                            // Với việc đã lưu ChatInfo trước trong CreateChatCommand, Id sẽ luôn > 0
                            if (command.ChatInfo.Id > 0)
                            {
                                _chatInfoRepository.Update(command.ChatInfo);
                                await _unitOfWork.SaveChangesAsync(cancellationToken);

                                _logger.LogInformation("Updated ChatInfo {ChatCode} with new SessionChatId {SessionId}", command.ChatInfo.Code, sessionId);
                            }
                            else
                            {
                                _logger.LogWarning("ChatInfo {ChatCode} has invalid Id {Id}, cannot update", command.ChatInfo.Code, command.ChatInfo.Id);
                            }
                        }
                    }
                }

                var request = new ChatAgentRequestModel
                {
                    SessionId = sessionId,
                    QuestionInput = command.UserMessage,
                    ModelName = _llmConfig.Value.DefaultModel,
                    CollectionName = "",
                    UseMultiCollection = false,
                    EnableThinking = true,
                    ProviderType = _llmConfig.Value.ProviderType,
                    target_lang = command.Language ?? "en"
                };

                // Handle image URLs if files are provided
                if (command.Files?.Count > 0)
                {
                   request.ImageUrls = command.Files.Select(file => 
                       _urlHelper.BuildFileChatStorageUrl(_config.BaseUrl, file.Name)).ToList();
                }
                else
                {
                   request.ImageUrls = new List<string>();
                }

                return request;
            }
        }
    }
} 