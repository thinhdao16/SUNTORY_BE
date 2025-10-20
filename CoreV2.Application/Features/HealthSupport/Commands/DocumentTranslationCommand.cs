using CoreV2.Application.Services;
using CoreV2.Application.Repositories;
using CoreV2.Application.Repositories.Base;
using CoreV2.Domain.Models.Chat;
using CoreV2.Domain.Models.Organization;
using CoreV2.Domain.Models.Common;
using CoreV2.Domain.Constants;
using MediatR;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Configuration;
using System.Text.Json;
using CoreV2.Domain.Entities;
using CoreV2.Application.Helpers;
using CoreV2.Application.Models.Common;

namespace CoreV2.Application.Features.HealthSupport.Commands
{
    public class DocumentTranslationCommand : IRequest<string>
    {
        public string UserMessage { get; set; } = string.Empty;
        public List<MediaCreateChatModel>? Files { get; set; }
        public ulong UserId { get; set; }
        public string Language { get; set; }
        public ChatInfo? ChatInfo { get; set; }

        public class DocumentTranslationCommandHandler : IRequestHandler<DocumentTranslationCommand, string>
        {
            private readonly IDocumentTranslationService _documentTranslationService;
            private readonly IChatInfoRepository _chatInfoRepository;
            private readonly IUnitOfWork _unitOfWork;
            private readonly ISessionService _sessionService;
            private readonly Config _config;
            private readonly ILogger<DocumentTranslationCommandHandler> _logger;
            private readonly IOptions<LLMConfiguration> _llmConfig;
            private readonly UrlHelper _urlHelper;

            public DocumentTranslationCommandHandler(
                IDocumentTranslationService documentTranslationService,
                IChatInfoRepository chatInfoRepository,
                IUnitOfWork unitOfWork,
                ISessionService sessionService,
                IOptions<Config> config,
                ILogger<DocumentTranslationCommandHandler> logger,
                IOptions<LLMConfiguration> llmConfig,
                UrlHelper urlHelper)
            {
                _documentTranslationService = documentTranslationService;
                _chatInfoRepository = chatInfoRepository;
                _unitOfWork = unitOfWork;
                _sessionService = sessionService;
                _config = config.Value;
                _logger = logger;
                _llmConfig = llmConfig;
                _urlHelper = urlHelper;
            }

            public async Task<string> Handle(DocumentTranslationCommand request, CancellationToken cancellationToken)
            {
                try
                {
                    var documentTranslationRequest = await CreateDocumentTranslationRequestAsync(request, cancellationToken);
                    var translation = await _documentTranslationService.GetDocumentTranslationAsync(documentTranslationRequest, cancellationToken);
                    
                    return translation;
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Error processing DocumentTranslation request for user {UserId}", request.UserId);
                    return "An error occurred while translating the document. Please try again later.";
                }
            }

            private async Task<DocumentTranslationRequestModel> CreateDocumentTranslationRequestAsync(DocumentTranslationCommand command, CancellationToken cancellationToken)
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

                var request = new DocumentTranslationRequestModel
                {
                    SessionId = sessionId,
                    Text = command.UserMessage,
                    TargetLang = command.Language,
                    Model = _llmConfig.Value.DefaultModel,
                    ProviderType = _llmConfig.Value.ProviderType,
                    EnableThinking = true
                };

                // Handle all files if available
                if (command.Files?.Count > 0)
                {
                    request.ImagePaths = command.Files.Select(file => 
                        _urlHelper.BuildFileChatStorageUrl(_config.BaseUrl, file.Name)).ToList();
                }

                return request;
            }
        }
    }
} 