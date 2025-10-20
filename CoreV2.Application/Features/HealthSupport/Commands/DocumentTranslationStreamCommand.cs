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
    public class DocumentTranslationStreamCommand : IRequest<IAsyncEnumerable<string>>
    {
        public string UserMessage { get; set; } = string.Empty;
        public List<MediaCreateChatModel>? Files { get; set; }
        public ulong UserId { get; set; }
        public string Language { get; set; }
        public ChatInfo? ChatInfo { get; set; }

        public class DocumentTranslationStreamCommandHandler : IRequestHandler<DocumentTranslationStreamCommand, IAsyncEnumerable<string>>
        {
            private readonly IDocumentTranslationService _documentTranslationService;
            private readonly IChatInfoRepository _chatInfoRepository;
            private readonly IUnitOfWork _unitOfWork;
            private readonly ISessionService _sessionService;
            private readonly HttpClient _httpClient;
            private readonly IConfiguration _configuration;
            private readonly Config _config;
            private readonly ILogger<DocumentTranslationStreamCommandHandler> _logger;
            private readonly IOptions<LLMConfiguration> _llmConfig;
            private readonly UrlHelper _urlHelper;
            public DocumentTranslationStreamCommandHandler(
                IDocumentTranslationService documentTranslationService,
                IChatInfoRepository chatInfoRepository,
                IUnitOfWork unitOfWork,
                ISessionService sessionService,
                HttpClient httpClient,
                IConfiguration configuration,
                IOptions<Config> config,
                ILogger<DocumentTranslationStreamCommandHandler> logger,
                IOptions<LLMConfiguration> llmConfig,
                UrlHelper urlHelper)
            {
                _documentTranslationService = documentTranslationService;
                _chatInfoRepository = chatInfoRepository;
                _unitOfWork = unitOfWork;
                _sessionService = sessionService;
                _httpClient = httpClient;
                _configuration = configuration;
                _config = config.Value;
                _logger = logger;
                _llmConfig = llmConfig;
                _urlHelper = urlHelper;
                // Thiết lập timeout cho HttpClient - mặc định 10 phút (600 giây)
                var timeoutSeconds = _configuration.GetValue<int>("LLM:TimeoutSeconds", 600);
                _httpClient.Timeout = TimeSpan.FromSeconds(timeoutSeconds);
            }

            public async Task<IAsyncEnumerable<string>> Handle(DocumentTranslationStreamCommand request, CancellationToken cancellationToken)
            {
                try
                {
                    var documentTranslationRequest = await CreateDocumentTranslationRequestAsync(request, cancellationToken);
                    var streamResults = _documentTranslationService.GetDocumentTranslationStreamAsync(documentTranslationRequest, cancellationToken);
                    
                    return streamResults;
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Error processing DocumentTranslation stream request for user {UserId}", request.UserId);
                    return CreateErrorStream("An error occurred while processing the document translation request. Please try again later.");
                }
            }

            private async IAsyncEnumerable<string> CreateErrorStream(string errorMessage)
            {
                yield return errorMessage;
            }

            private async Task<DocumentTranslationRequestModel> CreateDocumentTranslationRequestAsync(DocumentTranslationStreamCommand command, CancellationToken cancellationToken)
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