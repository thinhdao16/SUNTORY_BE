using AutoMapper;
using CoreV2.Application.Repositories;
using CoreV2.Application.Repositories.Base;
using CoreV2.Application.Services;
using CoreV2.Domain.Entities;
using CoreV2.Domain.Models.Chat;
using CoreV2.Domain.Models.Organization;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using System.ComponentModel.DataAnnotations;
using System.Text;
using CoreV2.Application.Helpers;
using CoreV2.Domain.Constants;
using CoreV2.Domain.Models.Common;
using static CoreV2.Domain.Constants.AppEnums;
using CoreV2.Domain.Constants;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using CoreV2.Application.Features.HealthSupport.Commands;
using CoreV2.Application.Helpers;

namespace CoreV2.Application.Features.ChatBot.Commands
{
    public class CreateStreamChatCommand : BaseFields, IRequest<CreateChatResponseModel?>
    {
        public string? ChatCode { get; set; }
        
        public string? MessageText { get; set; } = "";

        public int? Topic { get; set; }

        public string Language { get; set; } = "en";

        public string DeviceId { get; set; } = "";
        
        public List<MediaCreateChatModel>? Files { get; set; }

        public class CreateStreamChatCommandHandler : BaseFields, IRequestHandler<CreateStreamChatCommand, CreateChatResponseModel?>
        {
            private readonly IChatMessageRepository _chatMessageRepository;
            private readonly IChatInfoRepository _chatInfoRepository;
            private readonly IChatParticipantRepository _chatParticipantRepository;
            private readonly IChatAttachmentRepository _chatAttachmentRepository;
            private readonly IDeviceRepository _deviceRepository;
            private readonly IUnitOfWork _unitOfWork;
            private readonly IMapper _mapper;
            private readonly IChatNotificationService _chatNotificationService;
            private readonly ILogger<CreateStreamChatCommandHandler> _logger;
            private readonly Config _config;
            private readonly IMediator _mediator;
            private readonly IServiceScopeFactory _serviceScopeFactory;
            private readonly UrlHelper _urlHelper;

            public CreateStreamChatCommandHandler(
                IChatMessageRepository chatMessageRepository,
                IChatInfoRepository chatInfoRepository,
                IChatParticipantRepository chatParticipantRepository,
                IChatAttachmentRepository chatAttachmentRepository,
                IDeviceRepository deviceRepository,
                IUnitOfWork unitOfWork,
                IMapper mapper,
                IChatNotificationService chatNotificationService,
                ILogger<CreateStreamChatCommandHandler> logger,
                IOptions<Config> config,
                IMediator mediator,
                IServiceScopeFactory serviceScopeFactory,
                UrlHelper urlHelper
                )
            {
                _chatMessageRepository = chatMessageRepository;
                _chatInfoRepository = chatInfoRepository;
                _chatParticipantRepository = chatParticipantRepository;
                _chatAttachmentRepository = chatAttachmentRepository;
                _deviceRepository = deviceRepository;
                _unitOfWork = unitOfWork;
                _mapper = mapper;
                _chatNotificationService = chatNotificationService;
                _logger = logger;
                _config = config.Value;
                _mediator = mediator;
                _serviceScopeFactory = serviceScopeFactory;
                _urlHelper = urlHelper;
            }

            public async Task<CreateChatResponseModel?> Handle(CreateStreamChatCommand request, CancellationToken cancellationToken)
            {
                ChatInfo chatInfo;

                int messageType = 0;

                if (request.Files != null && request.Files.Count > 0) {
                    messageType = Convert.ToInt32(AppEnums.MessageType.File);
                } else {
                    messageType = Convert.ToInt32(AppEnums.MessageType.Text);
                }
                
                // 1. Kiểm tra hoặc tạo ChatInfo
                if (!string.IsNullOrEmpty(request.ChatCode))
                {
                    chatInfo = await _chatInfoRepository.GetOne(c => c.Code == request.ChatCode && c.DeleteDate == null, cancellationToken: cancellationToken);
                    if (chatInfo == null)
                    {
                        throw new Exception("Cannot create chat or chat does not exist"); // Chat không tồn tại
                    }
                }
                else
                {
                    // Tạo ChatInfo mới
                    chatInfo = new ChatInfo
                    {
                        Code = Guid.NewGuid().ToString(),
                        Title = "New Chat " + Guid.NewGuid().ToString(),
                        Type = Convert.ToInt32(AppEnums.ChatInfoType.UserVsBot),
                        Topic = request.Topic, 
                        Status = Convert.ToInt32(AppEnums.NormalStatus.Active),
                        CreateDate = DateTime.Now,
                        CreateUser = request.UserId
                    };
                    
                    _chatInfoRepository.Add(chatInfo);
                    
                    // Tạo ChatParticipant cho user
                    var userParticipant = new ChatParticipant
                    {
                        ChatInfo = chatInfo, // Sử dụng navigation property
                        UserId = request.UserId,
                        Type = Convert.ToInt32(AppEnums.ChatParticipantType.User),
                        IsQuiet = 0,
                        IsAdmin = 1, // Creator is admin
                        CreateDate = DateTime.Now,
                        CreateUser = request.UserId
                    };
                    _chatParticipantRepository.Add(userParticipant);
                    
                    // Tạo ChatParticipant cho Bot nếu có Topic
                    if (request.Topic.HasValue)
                    {
                        var botId = GetBotIdByTopic(request.Topic.Value);
                        if (botId.HasValue)
                        {
                            var botParticipant = new ChatParticipant
                            {
                                ChatInfo = chatInfo, // Sử dụng navigation property
                                BotInfoId = botId.Value,
                                Type = Convert.ToInt32(AppEnums.ChatParticipantType.Bot),
                                IsQuiet = 0,
                                IsAdmin = 0,
                                CreateDate = DateTime.Now,
                                CreateUser = request.UserId
                            };
                            
                            _chatParticipantRepository.Add(botParticipant);
                        }
                    }
                }

                // 2. Lấy tin nhắn gần nhất trong ChatInfo để làm ReplyToMessage
                ChatMessage? latestMessage = null;
                if (!string.IsNullOrEmpty(request.ChatCode)) // Chỉ áp dụng cho chat đã tồn tại
                {
                    latestMessage = await _chatMessageRepository.GetOne(
                        m => m.ChatInfoId == chatInfo.Id && m.DeleteDate == null,
                        orderBy: query => query.OrderByDescending(m => m.CreateDate),
                        cancellationToken: cancellationToken);
                }

                // 3. Tạo ChatMessage của User
                var userChatMessage = new ChatMessage
                {
                    Code = Guid.NewGuid().ToString(),
                    UserId = request.UserId,
                    MessageText = request.MessageText,
                    MessageType = messageType,
                    SenderType = Convert.ToInt32(AppEnums.SenderType.User),
                    HasAttachment = (sbyte)(request.Files?.Count > 0 ? 1 : 0),
                    IsRead = 0,
                    ReplyToMessage = latestMessage, // Sử dụng tin nhắn gần nhất thay vì null
                    Status = Convert.ToInt32(AppEnums.NormalStatus.Active),
                    ChatInfo = chatInfo, // Sử dụng navigation property
                    CreateDate = DateTime.Now,
                    CreateUser = request.UserId
                };

                _chatMessageRepository.Add(userChatMessage);

                // 4. Lưu ChatAttachment nếu có files
                if (request.Files?.Count > 0)
                {
                    foreach (var file in request.Files)
                    {
                        var attachment = new ChatAttachment
                        {
                            ChatMessage = userChatMessage, // Sử dụng navigation property thay vì ChatMessageId
                            FileUrl = file.Name,
                            FileName = file.Name,
                            FileType = FileHelper.GetFileTypeFromExtension(file.Name),
                            CreateDate = DateTime.Now,
                            CreateUser = request.UserId
                        };
                        
                        _chatAttachmentRepository.Add(attachment);
                    }
                }

                await _unitOfWork.SaveChangesAsync(cancellationToken);

                // 5. Tạo ChatMessage reply từ Bot với streaming
                if (chatInfo.Topic.HasValue)
                {
                    var botId = GetBotIdByTopic(chatInfo.Topic.Value);
                    if (botId.HasValue)
                    {
                        // Tạo bot message với placeholder content trước
                        var botChatMessage = new ChatMessage
                        {
                            Code = Guid.NewGuid().ToString(),
                            BotInfoId = botId.Value,
                            MessageText = ChatMessageStatusType.PENDING_MESSAGE.ToString(), // Sẽ được cập nhật từ streaming
                            MessageType = Convert.ToInt32(AppEnums.MessageType.Text),
                            SenderType = Convert.ToInt32(AppEnums.SenderType.Bot),
                            HasAttachment = 0,
                            IsRead = 0,
                            ReplyToMessage = userChatMessage, // Sử dụng navigation property
                            Status = Convert.ToInt32(AppEnums.NormalStatus.Active),
                            ChatInfo = chatInfo, // Sử dụng navigation property
                            CreateDate = DateTime.Now,
                            CreateUser = request.UserId
                        };
                        
                        _chatMessageRepository.Add(botChatMessage);
                        await _unitOfWork.SaveChangesAsync(cancellationToken);

                        // Bắt đầu streaming bot response - tạo CancellationToken mới cho background task
                        var backgroundCts = new CancellationTokenSource();
                        _ = Task.Run(async () => await GenerateStreamBotResponseAsync(
                            request.DeviceId,
                            chatInfo.Id, 
                            chatInfo.Code,
                            chatInfo.Topic.Value, 
                            request.MessageText, 
                            request.Language, 
                            request.UserId, 
                            botChatMessage.Id, 
                            botChatMessage.Code,
                            userChatMessage.Id,
                            userChatMessage.Code,
                            request.Files,
                            backgroundCts.Token)); // Sử dụng token mới thay vì cancellationToken
                    }
                }

                // Lấy thông tin user message đã lưu với đầy đủ thông tin để trả về
                var userMessageFromDb = await _chatMessageRepository.GetOne(m => 
                    m.Id == userChatMessage.Id,
                    includes: query => query.Include(cm => cm.User)
                                           .Include(cm => cm.ChatInfo)
                                           .Include(cm => cm.ChatAttachments.Where(ca => ca.DeleteDate == null)),
                    cancellationToken: cancellationToken);

                // Tạo response model
                ChatMessageListModel? userMessageModel = null;
                if (userMessageFromDb != null)
                {
                    userMessageModel = _mapper.Map<ChatMessageListModel>(userMessageFromDb);
                    
                    // Format UserAvatar nếu cần
                    if (!string.IsNullOrEmpty(userMessageModel.UserAvatar) && !userMessageModel.UserAvatar.StartsWith("http"))
                    {
                        userMessageModel.UserAvatar = _urlHelper.BuildAvatarStorageUrl(_config.BaseUrl, userMessageModel.UserAvatar);
                    }

                    // Format FileUrl của ChatAttachments
                    if (userMessageModel.ChatAttachments != null && userMessageModel.ChatAttachments.Count > 0)
                    {
                        foreach (var attachment in userMessageModel.ChatAttachments)
                        {
                            if (!string.IsNullOrEmpty(attachment.FileUrl) && !attachment.FileUrl.StartsWith("http"))
                            {
                                attachment.FileUrl = _urlHelper.BuildFileChatStorageUrl(_config.BaseUrl, attachment.FileUrl);
                            }
                        }
                    }
                }

                // Trả về response chứa cả ChatInfo và UserChatMessage
                var response = new CreateChatResponseModel
                {
                    UserChatMessage = userMessageModel
                };

                return response;
            }

            private async Task GenerateStreamBotResponseAsync(string deviceId, ulong chatInfoId, string chatCode, int topic, string userMessage, string language, ulong userId, ulong botMessageId, string botMessageCode, ulong userMessageId, string userMessageCode, List<MediaCreateChatModel>? files, CancellationToken cancellationToken)
            {
                // Tạo scope mới để tránh ObjectDisposedException
                using var scope = _serviceScopeFactory.CreateScope();
                var scopedChatMessageRepository = scope.ServiceProvider.GetRequiredService<IChatMessageRepository>();
                var scopedChatInfoRepository = scope.ServiceProvider.GetRequiredService<IChatInfoRepository>();
                var scopedUnitOfWork = scope.ServiceProvider.GetRequiredService<IUnitOfWork>();

                try
                {
                    // Thêm kiểm tra cancellation token trước khi bắt đầu
                    cancellationToken.ThrowIfCancellationRequested();

                    // Kiểm tra nếu topic là MedicalSupport thì sử dụng HealthAnalysisSupportStreamCommand
                    if (topic == (int)TopicType.MedicalSupport)
                    {
                        await GenerateHealthAnalysisStreamBotResponseAsync(deviceId, chatInfoId, chatCode, userMessage, language, userId, botMessageId, botMessageCode, userMessageId, userMessageCode, files, cancellationToken);
                    }
                    else if (topic == (int)TopicType.DocumentTranslation)
                    {
                        await GenerateDocumentTranslationStreamBotResponseAsync(deviceId, chatInfoId, chatCode, userMessage, language, userId, botMessageId, botMessageCode, userMessageId, userMessageCode, files, cancellationToken);
                    }
                    else if (topic == (int)TopicType.ProductInformation)
                    {
                        await GenerateHealthAnalysisStreamBotResponseAsync(deviceId, chatInfoId, chatCode, userMessage, language, userId, botMessageId, botMessageCode, userMessageId, userMessageCode, files, cancellationToken);
                    }
                    else if (topic == (int)TopicType.FoodDiscovery)
                    {
                        await GenerateFoodDiscoveryStreamBotResponseAsync(deviceId, chatInfoId, chatCode, userMessage, language, userId, botMessageId, botMessageCode, userMessageId, userMessageCode, files, cancellationToken);
                    }
                    else if (topic == (int)TopicType.Chat)
                    {
                        await GenerateChatAgentStreamBotResponseAsync(deviceId, chatInfoId, chatCode, userMessage, language, userId, botMessageId, botMessageCode, userMessageId, userMessageCode, files, cancellationToken);
                    }
                }
                catch (OperationCanceledException)
                {
                    _logger.LogInformation("Streaming bot response was cancelled for topic {Topic}", topic);
                    // Không throw lại exception này vì đây là trường hợp bình thường
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Error in streaming bot response for topic {Topic}", topic);
                    
                    // Gửi error message qua SignalR (với try-catch để tránh lỗi khi gửi)
                    try
                    {
                        await SendStreamErrorToParticipants(deviceId, chatInfoId, chatCode, botMessageId, botMessageCode, userMessageId, userMessageCode, ChatMessageStatusType.FAILED_MESSAGE.ToString(), userId, CancellationToken.None);
                    }
                    catch (Exception sendEx)
                    {
                        _logger.LogError(sendEx, "Error sending stream error notification");
                    }
                }
            }

            private async Task SendStreamChunkToParticipants(string deviceId, ulong chatInfoId, string chatCode, ulong botMessageId, string botMessageCode, ulong userMessageId, string userMessageCode, string chunk, string completeText, ulong userId, CancellationToken cancellationToken)
            {
                using var scope = _serviceScopeFactory.CreateScope();
                var scopedChatParticipantRepository = scope.ServiceProvider.GetRequiredService<IChatParticipantRepository>();
                var scopedDeviceRepository = scope.ServiceProvider.GetRequiredService<IDeviceRepository>();

                try
                {
                    // Lấy danh sách participants
                    var participants = await scopedChatParticipantRepository.Get(p => 
                        p.ChatInfoId == chatInfoId && 
                        p.DeleteDate == null && 
                        p.UserId.HasValue).ToListAsync(cancellationToken);

                    foreach (var participant in participants)
                    {
                        if (participant.UserId.HasValue)
                        {
                            // Lấy device của user để gửi streaming chunk
                            var devices = await scopedDeviceRepository.Get(d => 
                                d.UserId == participant.UserId.Value && 
                                d.Status == Convert.ToInt32(AppEnums.NormalStatus.Active)
                            ).ToListAsync(cancellationToken);

                            foreach (var device in devices)
                            {
                                if (device.DeviceId == deviceId)
                                {
                                    // Gửi streaming chunk qua SignalR
                                    await _chatNotificationService.SendStreamChunkAsync(device.DeviceId, chatCode, botMessageId, botMessageCode, userMessageId, userMessageCode, chunk, completeText, cancellationToken);
                                }
                                
                            }
                        }
                    }
                }
                catch (Exception ex)
                {
                    _logger.LogError($"Error sending stream chunk: {ex.Message}");
                }
            }

            private async Task SendStreamCompleteToParticipants(string deviceId, ulong chatInfoId, string chatCode, ulong botMessageId, string botMessageCode, ulong userMessageId, string userMessageCode, ulong userId, CancellationToken cancellationToken)
            {
                using var scope = _serviceScopeFactory.CreateScope();
                var scopedChatParticipantRepository = scope.ServiceProvider.GetRequiredService<IChatParticipantRepository>();
                var scopedDeviceRepository = scope.ServiceProvider.GetRequiredService<IDeviceRepository>();

                try
                {
                    var participants = await scopedChatParticipantRepository.Get(p => 
                        p.ChatInfoId == chatInfoId && 
                        p.DeleteDate == null && 
                        p.UserId.HasValue).ToListAsync(cancellationToken);

                    foreach (var participant in participants)
                    {
                        if (participant.UserId.HasValue)
                        {
                            var devices = await scopedDeviceRepository.Get(d => 
                                d.UserId == participant.UserId.Value && 
                                d.Status == Convert.ToInt32(AppEnums.NormalStatus.Active)
                            ).ToListAsync(cancellationToken);

                            foreach (var device in devices)
                            {
                                if (device.DeviceId == deviceId)
                                {
                                    await _chatNotificationService.SendStreamCompleteAsync(device.DeviceId, chatCode, botMessageId, botMessageCode, userMessageId, userMessageCode, cancellationToken);
                                }
                            }
                        }
                    }
                }
                catch (Exception ex)
                {
                    _logger.LogError($"Error sending stream complete: {ex.Message}");
                }
            }

            private async Task SendStreamErrorToParticipants(string deviceId, ulong chatInfoId, string chatCode, ulong botMessageId, string botMessageCode, ulong userMessageId, string userMessageCode, string errorMessage, ulong userId, CancellationToken cancellationToken)
            {
                using var scope = _serviceScopeFactory.CreateScope();
                var scopedChatParticipantRepository = scope.ServiceProvider.GetRequiredService<IChatParticipantRepository>();
                var scopedDeviceRepository = scope.ServiceProvider.GetRequiredService<IDeviceRepository>();

                try
                {
                    var participants = await scopedChatParticipantRepository.Get(p => 
                        p.ChatInfoId == chatInfoId && 
                        p.DeleteDate == null && 
                        p.UserId.HasValue).ToListAsync(cancellationToken);

                    foreach (var participant in participants)
                    {
                        if (participant.UserId.HasValue)
                        {
                            var devices = await scopedDeviceRepository.Get(d => 
                                d.UserId == participant.UserId.Value && 
                                d.Status == Convert.ToInt32(AppEnums.NormalStatus.Active)
                            ).ToListAsync(cancellationToken);

                            foreach (var device in devices)
                            {
                                if (device.DeviceId == deviceId)
                                {
                                    await _chatNotificationService.SendStreamErrorAsync(device.DeviceId, chatCode, botMessageId, botMessageCode, userMessageId, userMessageCode, errorMessage, cancellationToken);
                                }
                            }
                        }
                    }
                }
                catch (Exception ex)
                {
                    _logger.LogError($"Error sending stream error: {ex.Message}");
                }
            }

            private async Task GenerateHealthAnalysisStreamBotResponseAsync(string deviceId, ulong chatInfoId, string chatCode, string userMessage, string language, ulong userId, ulong botMessageId, string botMessageCode, ulong userMessageId, string userMessageCode, List<MediaCreateChatModel>? files, CancellationToken cancellationToken)
            {
                using var scope = _serviceScopeFactory.CreateScope();
                var scopedChatMessageRepository = scope.ServiceProvider.GetRequiredService<IChatMessageRepository>();
                var scopedChatInfoRepository = scope.ServiceProvider.GetRequiredService<IChatInfoRepository>();
                var scopedUnitOfWork = scope.ServiceProvider.GetRequiredService<IUnitOfWork>();
                var scopedMediator = scope.ServiceProvider.GetRequiredService<IMediator>();

                try
                {
                    // Thêm kiểm tra cancellation trước khi bắt đầu
                    if (cancellationToken.IsCancellationRequested)
                    {
                        _logger.LogInformation("Health analysis streaming was cancelled before starting");
                        return;
                    }

                    // Lấy ChatInfo để pass vào command - sử dụng CancellationToken.None cho database operations
                    var chatInfo = await scopedChatInfoRepository.GetOne(c => c.Id == chatInfoId, cancellationToken: CancellationToken.None);
                    if (chatInfo == null)
                    {
                        _logger.LogError("ChatInfo not found for ID: {ChatInfoId}", chatInfoId);
                        await SendStreamErrorToParticipants(deviceId, chatInfoId, chatCode, botMessageId, botMessageCode, userMessageId, userMessageCode, "Unable to process health analysis request.", userId, CancellationToken.None);
                        return;
                    }

                    // Tạo HealthAnalysisSupportStreamCommand
                    var streamCommand = new HealthAnalysisSupportStreamCommand
                    {
                        UserMessage = userMessage,
                        Files = files,
                        UserId = userId,
                        Language = language,
                        ChatInfo = chatInfo
                    };

                    // Gọi command để lấy stream
                    var streamResults = await scopedMediator.Send(streamCommand, cancellationToken);
                    var completeResponse = new StringBuilder();

                    // Process stream chunks
                    await foreach (var chunk in streamResults.WithCancellation(cancellationToken))
                    {
                        if (cancellationToken.IsCancellationRequested)
                            break;

                        completeResponse.Append(chunk);

                        // Gửi chunk qua SignalR đến client
                        await SendStreamChunkToParticipants(deviceId, chatInfoId, chatCode, botMessageId, botMessageCode, userMessageId, userMessageCode, chunk, completeResponse.ToString(), userId, cancellationToken);
                    }

                    // Cập nhật message content trong database - sử dụng CancellationToken.None
                    var botMessageFromDb = await scopedChatMessageRepository.GetOne(m => m.Id == botMessageId, cancellationToken: CancellationToken.None);
                    if (botMessageFromDb != null)
                    {
                        botMessageFromDb.MessageText = completeResponse.ToString();
                        await scopedUnitOfWork.SaveChangesAsync(CancellationToken.None);
                    }

                    // Cập nhật Title của ChatInfo sau khi hoàn thành streaming
                    var finalResponse = completeResponse.ToString();
                    if (!string.IsNullOrEmpty(finalResponse))
                    {
                        var chatInfoForUpdate = await scopedChatInfoRepository.GetOne(c => c.Id == chatInfoId, cancellationToken: CancellationToken.None);
                        if (chatInfoForUpdate != null)
                        {
                            var cleanText = RemoveMarkdownFormatting(finalResponse);
                            var newTitle = cleanText.Length > 100 
                                ? cleanText.Substring(0, 100).Trim() + "..."
                                : cleanText.Trim();
                            
                            chatInfoForUpdate.Title = newTitle;
                            await scopedUnitOfWork.SaveChangesAsync(CancellationToken.None);
                        }
                    }

                    // Gửi signal hoàn thành streaming
                    await SendStreamCompleteToParticipants(deviceId, chatInfoId, chatCode, botMessageId, botMessageCode, userMessageId, userMessageCode, userId, cancellationToken);
                }
                catch (OperationCanceledException)
                {
                    _logger.LogInformation("Health analysis streaming was cancelled for user {UserId}", userId);
                }
                catch (HealthAnalysisTimeoutException timeoutEx)
                {
                    _logger.LogError(timeoutEx, "Health analysis streaming timed out after {TimeoutSeconds} seconds for user {UserId}", timeoutEx.TimeoutSeconds, userId);
                    
                    // Cập nhật MessageText của botChatMessage với thông tin timeout
                    try
                    {
                        string message = ChatMessageStatusType.FAILED_MESSAGE.ToString();

                        // Gửi error message qua SignalR
                        await SendStreamErrorToParticipants(deviceId, chatInfoId, chatCode, botMessageId, botMessageCode, userMessageId, userMessageCode, message, userId, CancellationToken.None);

                        var botMessageFromDb = await scopedChatMessageRepository.GetOne(m => m.Id == botMessageId, cancellationToken: CancellationToken.None);
                        if (botMessageFromDb != null)
                        {
                            botMessageFromDb.MessageText = message;
                            await scopedUnitOfWork.SaveChangesAsync(CancellationToken.None);
                        }
                    }
                    catch (Exception cleanupEx)
                    {
                        _logger.LogError(cleanupEx, "Error during cleanup after health analysis streaming timeout");
                    }
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Error in health analysis streaming for user {UserId}", userId);
                    
                    // Cập nhật MessageText của botChatMessage với thông tin lỗi
                    try
                    {
                        string message = ChatMessageStatusType.FAILED_MESSAGE.ToString();

                        // Gửi error message qua SignalR
                        await SendStreamErrorToParticipants(deviceId, chatInfoId, chatCode, botMessageId, botMessageCode, userMessageId, userMessageCode, message, userId, CancellationToken.None);

                        var botMessageFromDb = await scopedChatMessageRepository.GetOne(m => m.Id == botMessageId, cancellationToken: CancellationToken.None);
                        if (botMessageFromDb != null)
                        {
                            botMessageFromDb.MessageText = message;
                            await scopedUnitOfWork.SaveChangesAsync(CancellationToken.None);
                        } 
                    }
                    catch (Exception cleanupEx)
                    {
                        _logger.LogError(cleanupEx, "Error during cleanup after health analysis streaming failure");
                    }
                }
            }

            private async Task GenerateDocumentTranslationStreamBotResponseAsync(string deviceId, ulong chatInfoId, string chatCode, string userMessage, string language, ulong userId, ulong botMessageId, string botMessageCode, ulong userMessageId, string userMessageCode, List<MediaCreateChatModel>? files, CancellationToken cancellationToken)
            {
                using var scope = _serviceScopeFactory.CreateScope();
                var scopedChatMessageRepository = scope.ServiceProvider.GetRequiredService<IChatMessageRepository>();
                var scopedChatInfoRepository = scope.ServiceProvider.GetRequiredService<IChatInfoRepository>();
                var scopedUnitOfWork = scope.ServiceProvider.GetRequiredService<IUnitOfWork>();
                var scopedMediator = scope.ServiceProvider.GetRequiredService<IMediator>();

                try
                {
                    // Thêm kiểm tra cancellation trước khi bắt đầu
                    if (cancellationToken.IsCancellationRequested)
                    {
                        _logger.LogInformation("Document translation streaming was cancelled before starting");
                        return;
                    }

                    // Lấy ChatInfo để pass vào command - sử dụng CancellationToken.None cho database operations
                    var chatInfo = await scopedChatInfoRepository.GetOne(c => c.Id == chatInfoId, cancellationToken: CancellationToken.None);
                    if (chatInfo == null)
                    {
                        _logger.LogError("ChatInfo not found for ID: {ChatInfoId}", chatInfoId);
                        await SendStreamErrorToParticipants(deviceId, chatInfoId, chatCode, botMessageId, botMessageCode, userMessageId, userMessageCode, "Unable to process document translation request.", userId, CancellationToken.None);
                        return;
                    }

                    // Tạo DocumentTranslationStreamCommand
                    var streamCommand = new DocumentTranslationStreamCommand
                    {
                        UserMessage = userMessage,
                        Files = files,
                        UserId = userId,
                        Language = language,
                        ChatInfo = chatInfo
                    };

                    // Gọi command để lấy stream
                    var streamResults = await scopedMediator.Send(streamCommand, cancellationToken);
                    var completeResponse = new StringBuilder();

                    // Process stream chunks
                    await foreach (var chunk in streamResults.WithCancellation(cancellationToken))
                    {
                        if (cancellationToken.IsCancellationRequested)
                            break;

                        completeResponse.Append(chunk);

                        // Gửi chunk qua SignalR đến client
                        await SendStreamChunkToParticipants(deviceId, chatInfoId, chatCode, botMessageId, botMessageCode, userMessageId, userMessageCode, chunk, completeResponse.ToString(), userId, cancellationToken);
                    }

                    // Cập nhật message content trong database - sử dụng CancellationToken.None
                    var botMessageFromDb = await scopedChatMessageRepository.GetOne(m => m.Id == botMessageId, cancellationToken: CancellationToken.None);
                    if (botMessageFromDb != null)
                    {
                        botMessageFromDb.MessageText = completeResponse.ToString();
                        await scopedUnitOfWork.SaveChangesAsync(CancellationToken.None);
                    }

                    // Cập nhật Title của ChatInfo sau khi hoàn thành streaming
                    var finalResponse = completeResponse.ToString();
                    if (!string.IsNullOrEmpty(finalResponse))
                    {
                        var chatInfoForUpdate = await scopedChatInfoRepository.GetOne(c => c.Id == chatInfoId, cancellationToken: CancellationToken.None);
                        if (chatInfoForUpdate != null)
                        {
                            var cleanText = RemoveMarkdownFormatting(finalResponse);
                            var newTitle = cleanText.Length > 100 
                                ? cleanText.Substring(0, 100).Trim() + "..."
                                : cleanText.Trim();
                            
                            chatInfoForUpdate.Title = newTitle;
                            await scopedUnitOfWork.SaveChangesAsync(CancellationToken.None);
                        }
                    }

                    // Gửi signal hoàn thành streaming
                    await SendStreamCompleteToParticipants(deviceId, chatInfoId, chatCode, botMessageId, botMessageCode, userMessageId, userMessageCode, userId, cancellationToken);
                }
                catch (OperationCanceledException)
                {
                    _logger.LogInformation("Document translation streaming was cancelled for user {UserId}", userId);
                }
                catch (DocumentTranslationTimeoutException timeoutEx)
                {
                    _logger.LogError(timeoutEx, "Document translation streaming timed out after {TimeoutSeconds} seconds for user {UserId}", timeoutEx.TimeoutSeconds, userId);
                    
                    // Cập nhật MessageText của botChatMessage với thông tin timeout
                    try
                    {
                        string message = ChatMessageStatusType.FAILED_MESSAGE.ToString();

                        // Gửi error message qua SignalR
                        await SendStreamErrorToParticipants(deviceId, chatInfoId, chatCode, botMessageId, botMessageCode, userMessageId, userMessageCode, message, userId, CancellationToken.None);

                        var botMessageFromDb = await scopedChatMessageRepository.GetOne(m => m.Id == botMessageId, cancellationToken: CancellationToken.None);
                        if (botMessageFromDb != null)
                        {
                            botMessageFromDb.MessageText = message;
                            await scopedUnitOfWork.SaveChangesAsync(CancellationToken.None);
                        }
                    }
                    catch (Exception cleanupEx)
                    {
                        _logger.LogError(cleanupEx, "Error during cleanup after document translation streaming timeout");
                    }
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Error in document translation streaming for user {UserId}", userId);
                    
                    // Cập nhật MessageText của botChatMessage với thông tin lỗi
                    try
                    {
                        string message = ChatMessageStatusType.FAILED_MESSAGE.ToString();

                        // Gửi error message qua SignalR
                        await SendStreamErrorToParticipants(deviceId, chatInfoId, chatCode, botMessageId, botMessageCode, userMessageId, userMessageCode, message, userId, CancellationToken.None);

                        var botMessageFromDb = await scopedChatMessageRepository.GetOne(m => m.Id == botMessageId, cancellationToken: CancellationToken.None);
                        if (botMessageFromDb != null)
                        {
                            botMessageFromDb.MessageText = message;
                            await scopedUnitOfWork.SaveChangesAsync(CancellationToken.None);
                        }
                    }
                    catch (Exception cleanupEx)
                    {
                        _logger.LogError(cleanupEx, "Error during cleanup after document translation streaming failure");
                    }
                }
            }

            private async Task GenerateProductInformationStreamBotResponseAsync(string deviceId, ulong chatInfoId, string chatCode, string userMessage, string language, ulong userId, ulong botMessageId, string botMessageCode, ulong userMessageId, string userMessageCode, List<MediaCreateChatModel>? files, CancellationToken cancellationToken)
            {
                using var scope = _serviceScopeFactory.CreateScope();
                var scopedChatMessageRepository = scope.ServiceProvider.GetRequiredService<IChatMessageRepository>();
                var scopedChatInfoRepository = scope.ServiceProvider.GetRequiredService<IChatInfoRepository>();
                var scopedUnitOfWork = scope.ServiceProvider.GetRequiredService<IUnitOfWork>();
                var scopedMediator = scope.ServiceProvider.GetRequiredService<IMediator>();

                try
                {
                    // Thêm kiểm tra cancellation trước khi bắt đầu
                    if (cancellationToken.IsCancellationRequested)
                    {
                        _logger.LogInformation("Product information streaming was cancelled before starting");
                        return;
                    }

                    // Lấy ChatInfo để pass vào command - sử dụng CancellationToken.None cho database operations
                    var chatInfo = await scopedChatInfoRepository.GetOne(c => c.Id == chatInfoId, cancellationToken: CancellationToken.None);
                    if (chatInfo == null)
                    {
                        _logger.LogError("ChatInfo not found for ID: {ChatInfoId}", chatInfoId);
                        await SendStreamErrorToParticipants(deviceId, chatInfoId, chatCode, botMessageId, botMessageCode, userMessageId, userMessageCode, "Unable to process product information request.", userId, CancellationToken.None);
                        return;
                    }

                    // Tạo ProductInformationStreamCommand
                    var streamCommand = new ProductInformationStreamCommand
                    {
                        UserMessage = userMessage,
                        Files = files,
                        UserId = userId,
                        Language = language,
                        ChatInfo = chatInfo
                    };

                    // Gọi command để lấy stream
                    var streamResults = await scopedMediator.Send(streamCommand, cancellationToken);
                    var completeResponse = new StringBuilder();

                    // Process stream chunks
                    await foreach (var chunk in streamResults.WithCancellation(cancellationToken))
                    {
                        if (cancellationToken.IsCancellationRequested)
                            break;

                        completeResponse.Append(chunk);

                        // Gửi chunk qua SignalR đến client
                        await SendStreamChunkToParticipants(deviceId, chatInfoId, chatCode, botMessageId, botMessageCode, userMessageId, userMessageCode, chunk, completeResponse.ToString(), userId, cancellationToken);
                    }

                    // Cập nhật message content trong database - sử dụng CancellationToken.None
                    var botMessageFromDb = await scopedChatMessageRepository.GetOne(m => m.Id == botMessageId, cancellationToken: CancellationToken.None);
                    if (botMessageFromDb != null)
                    {
                        botMessageFromDb.MessageText = completeResponse.ToString();
                        await scopedUnitOfWork.SaveChangesAsync(CancellationToken.None);
                    }

                    // Cập nhật Title của ChatInfo sau khi hoàn thành streaming
                    var finalResponse = completeResponse.ToString();
                    if (!string.IsNullOrEmpty(finalResponse))
                    {
                        var chatInfoForUpdate = await scopedChatInfoRepository.GetOne(c => c.Id == chatInfoId, cancellationToken: CancellationToken.None);
                        if (chatInfoForUpdate != null)
                        {
                            var cleanText = RemoveMarkdownFormatting(finalResponse);
                            var newTitle = cleanText.Length > 100 
                                ? cleanText.Substring(0, 100).Trim() + "..."
                                : cleanText.Trim();
                            
                            chatInfoForUpdate.Title = newTitle;
                            await scopedUnitOfWork.SaveChangesAsync(CancellationToken.None);
                        }
                    }

                    // Gửi signal hoàn thành streaming
                    await SendStreamCompleteToParticipants(deviceId, chatInfoId, chatCode, botMessageId, botMessageCode, userMessageId, userMessageCode, userId, cancellationToken);
                }
                catch (OperationCanceledException)
                {
                    _logger.LogInformation("Product information streaming was cancelled for user {UserId}", userId);
                }
                catch (DrugConsultationTimeoutException timeoutEx)
                {
                    _logger.LogError(timeoutEx, "Product information streaming timed out after {TimeoutSeconds} seconds for user {UserId}", timeoutEx.TimeoutSeconds, userId);
                    
                    // Cập nhật MessageText của botChatMessage với thông tin timeout
                    try
                    {
                        string message = ChatMessageStatusType.FAILED_MESSAGE.ToString();

                        // Gửi error message qua SignalR
                        await SendStreamErrorToParticipants(deviceId, chatInfoId, chatCode, botMessageId, botMessageCode, userMessageId, userMessageCode, message, userId, CancellationToken.None);

                        var botMessageFromDb = await scopedChatMessageRepository.GetOne(m => m.Id == botMessageId, cancellationToken: CancellationToken.None);
                        if (botMessageFromDb != null)
                        {
                            botMessageFromDb.MessageText = message;
                            await scopedUnitOfWork.SaveChangesAsync(CancellationToken.None);
                        }
                    }
                    catch (Exception cleanupEx)
                    {
                        _logger.LogError(cleanupEx, "Error during cleanup after product information streaming timeout");
                    }
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Error in product information streaming for user {UserId}", userId);
                    
                    // Cập nhật MessageText của botChatMessage với thông tin lỗi
                    try
                    {
                        string message = ChatMessageStatusType.FAILED_MESSAGE.ToString();

                        // Gửi error message qua SignalR
                        await SendStreamErrorToParticipants(deviceId, chatInfoId, chatCode, botMessageId, botMessageCode, userMessageId, userMessageCode, message, userId, CancellationToken.None);

                        var botMessageFromDb = await scopedChatMessageRepository.GetOne(m => m.Id == botMessageId, cancellationToken: CancellationToken.None);
                        if (botMessageFromDb != null)
                        {
                            botMessageFromDb.MessageText = message;
                            await scopedUnitOfWork.SaveChangesAsync(CancellationToken.None);
                        }
                    }
                    catch (Exception cleanupEx)
                    {
                        _logger.LogError(cleanupEx, "Error during cleanup after product information streaming failure");
                    }
                }
            }

            private async Task GenerateFoodDiscoveryStreamBotResponseAsync(string deviceId, ulong chatInfoId, string chatCode, string userMessage, string language, ulong userId, ulong botMessageId, string botMessageCode, ulong userMessageId, string userMessageCode, List<MediaCreateChatModel>? files, CancellationToken cancellationToken)
            {
                using var scope = _serviceScopeFactory.CreateScope();
                var scopedChatMessageRepository = scope.ServiceProvider.GetRequiredService<IChatMessageRepository>();
                var scopedChatInfoRepository = scope.ServiceProvider.GetRequiredService<IChatInfoRepository>();
                var scopedUnitOfWork = scope.ServiceProvider.GetRequiredService<IUnitOfWork>();
                var scopedMediator = scope.ServiceProvider.GetRequiredService<IMediator>();

                try
                {
                    // Thêm kiểm tra cancellation trước khi bắt đầu
                    if (cancellationToken.IsCancellationRequested)
                    {
                        _logger.LogInformation("Food discovery streaming was cancelled before starting");
                        return;
                    }

                    // Lấy ChatInfo để pass vào command - sử dụng CancellationToken.None cho database operations
                    var chatInfo = await scopedChatInfoRepository.GetOne(c => c.Id == chatInfoId, cancellationToken: CancellationToken.None);
                    if (chatInfo == null)
                    {
                        _logger.LogError("ChatInfo not found for ID: {ChatInfoId}", chatInfoId);
                        await SendStreamErrorToParticipants(deviceId, chatInfoId, chatCode, botMessageId, botMessageCode, userMessageId, userMessageCode, "Unable to process food discovery request.", userId, CancellationToken.None);
                        return;
                    }

                    // Tạo FoodConsultationStreamCommand
                    var streamCommand = new FoodConsultationStreamCommand
                    {
                        UserMessage = userMessage,
                        Files = files,
                        UserId = userId,
                        Language = language,
                        ChatInfo = chatInfo
                    };

                    // Gọi command để lấy stream
                    var streamResults = await scopedMediator.Send(streamCommand, cancellationToken);
                    var completeResponse = new StringBuilder();

                    // Process stream chunks
                    await foreach (var chunk in streamResults.WithCancellation(cancellationToken))
                    {
                        if (cancellationToken.IsCancellationRequested)
                            break;

                        completeResponse.Append(chunk);

                        // Gửi chunk qua SignalR đến client
                        await SendStreamChunkToParticipants(deviceId, chatInfoId, chatCode, botMessageId, botMessageCode, userMessageId, userMessageCode, chunk, completeResponse.ToString(), userId, cancellationToken);
                    }

                    // Cập nhật message content trong database - sử dụng CancellationToken.None
                    var botMessageFromDb = await scopedChatMessageRepository.GetOne(m => m.Id == botMessageId, cancellationToken: CancellationToken.None);
                    if (botMessageFromDb != null)
                    {
                        botMessageFromDb.MessageText = completeResponse.ToString();
                        await scopedUnitOfWork.SaveChangesAsync(CancellationToken.None);
                    }

                    // Cập nhật Title của ChatInfo sau khi hoàn thành streaming
                    var finalResponse = completeResponse.ToString();
                    if (!string.IsNullOrEmpty(finalResponse))
                    {
                        var chatInfoForUpdate = await scopedChatInfoRepository.GetOne(c => c.Id == chatInfoId, cancellationToken: CancellationToken.None);
                        if (chatInfoForUpdate != null)
                        {
                            var cleanText = RemoveMarkdownFormatting(finalResponse);
                            var newTitle = cleanText.Length > 100 
                                ? cleanText.Substring(0, 100).Trim() + "..."
                                : cleanText.Trim();
                            
                            chatInfoForUpdate.Title = newTitle;
                            await scopedUnitOfWork.SaveChangesAsync(CancellationToken.None);
                        }
                    }

                    // Gửi signal hoàn thành streaming
                    await SendStreamCompleteToParticipants(deviceId, chatInfoId, chatCode, botMessageId, botMessageCode, userMessageId, userMessageCode, userId, cancellationToken);
                }
                catch (OperationCanceledException)
                {
                    _logger.LogInformation("Food discovery streaming was cancelled for user {UserId}", userId);
                }
                catch (FoodConsultationTimeoutException timeoutEx)
                {
                    _logger.LogError(timeoutEx, "Food discovery streaming timed out after {TimeoutSeconds} seconds for user {UserId}", timeoutEx.TimeoutSeconds, userId);
                    
                    // Cập nhật MessageText của botChatMessage với thông tin timeout
                    try
                    {
                        string message = ChatMessageStatusType.FAILED_MESSAGE.ToString();

                        // Gửi error message qua SignalR
                        await SendStreamErrorToParticipants(deviceId, chatInfoId, chatCode, botMessageId, botMessageCode, userMessageId, userMessageCode, message, userId, CancellationToken.None);

                        var botMessageFromDb = await scopedChatMessageRepository.GetOne(m => m.Id == botMessageId, cancellationToken: CancellationToken.None);
                        if (botMessageFromDb != null)
                        {
                            botMessageFromDb.MessageText = message;
                            await scopedUnitOfWork.SaveChangesAsync(CancellationToken.None);
                        }
                    }
                    catch (Exception cleanupEx)
                    {
                        _logger.LogError(cleanupEx, "Error during cleanup after food discovery streaming timeout");
                    }
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Error in food discovery streaming for user {UserId}", userId);
                    
                    // Cập nhật MessageText của botChatMessage với thông tin lỗi
                    try
                    {
                        string message = ChatMessageStatusType.FAILED_MESSAGE.ToString();

                        // Gửi error message qua SignalR
                        await SendStreamErrorToParticipants(deviceId, chatInfoId, chatCode, botMessageId, botMessageCode, userMessageId, userMessageCode, message, userId, CancellationToken.None);

                        var botMessageFromDb = await scopedChatMessageRepository.GetOne(m => m.Id == botMessageId, cancellationToken: CancellationToken.None);
                        if (botMessageFromDb != null)
                        {
                            botMessageFromDb.MessageText = message;
                            await scopedUnitOfWork.SaveChangesAsync(CancellationToken.None);
                        }
                    }
                    catch (Exception cleanupEx)
                    {
                        _logger.LogError(cleanupEx, "Error during cleanup after food discovery streaming failure");
                    }
                }
            }

            private async Task GenerateChatAgentStreamBotResponseAsync(string deviceId, ulong chatInfoId, string chatCode, string userMessage, string language, ulong userId, ulong botMessageId, string botMessageCode, ulong userMessageId, string userMessageCode, List<MediaCreateChatModel>? files, CancellationToken cancellationToken)
            {
                using var scope = _serviceScopeFactory.CreateScope();
                var scopedChatMessageRepository = scope.ServiceProvider.GetRequiredService<IChatMessageRepository>();
                var scopedChatInfoRepository = scope.ServiceProvider.GetRequiredService<IChatInfoRepository>();
                var scopedUnitOfWork = scope.ServiceProvider.GetRequiredService<IUnitOfWork>();
                var scopedMediator = scope.ServiceProvider.GetRequiredService<IMediator>();

                try
                {
                    // Thêm kiểm tra cancellation trước khi bắt đầu
                    if (cancellationToken.IsCancellationRequested)
                    {
                        _logger.LogInformation("Chat agent streaming was cancelled before starting");
                        return;
                    }

                    // Lấy ChatInfo để pass vào command - sử dụng CancellationToken.None cho database operations
                    var chatInfo = await scopedChatInfoRepository.GetOne(c => c.Id == chatInfoId, cancellationToken: CancellationToken.None);
                    if (chatInfo == null)
                    {
                        _logger.LogError("ChatInfo not found for ID: {ChatInfoId}", chatInfoId);
                        await SendStreamErrorToParticipants(deviceId, chatInfoId, chatCode, botMessageId, botMessageCode, userMessageId, userMessageCode, "Unable to process chat request.", userId, CancellationToken.None);
                        return;
                    }

                    // Tạo ChatAgentStreamCommand
                    var streamCommand = new ChatAgentStreamCommand
                    {
                        UserMessage = userMessage,
                        Files = files,
                        UserId = userId,
                        Language = language,
                        ChatInfo = chatInfo
                    };

                    // Gọi command để lấy stream
                    var streamResults = await scopedMediator.Send(streamCommand, cancellationToken);
                    var completeResponse = new StringBuilder();

                    // Process stream chunks
                    await foreach (var chunk in streamResults.WithCancellation(cancellationToken))
                    {
                        if (cancellationToken.IsCancellationRequested)
                            break;

                        completeResponse.Append(chunk);

                        // Gửi chunk qua SignalR đến client
                        await SendStreamChunkToParticipants(deviceId, chatInfoId, chatCode, botMessageId, botMessageCode, userMessageId, userMessageCode, chunk, completeResponse.ToString(), userId, cancellationToken);
                    }

                    // Cập nhật message content trong database - sử dụng CancellationToken.None
                    var botMessageFromDb = await scopedChatMessageRepository.GetOne(m => m.Id == botMessageId, cancellationToken: CancellationToken.None);
                    if (botMessageFromDb != null)
                    {
                        botMessageFromDb.MessageText = completeResponse.ToString();
                        await scopedUnitOfWork.SaveChangesAsync(CancellationToken.None);
                    }

                    // Cập nhật Title của ChatInfo sau khi hoàn thành streaming
                    var finalResponse = completeResponse.ToString();
                    if (!string.IsNullOrEmpty(finalResponse))
                    {
                        var chatInfoForUpdate = await scopedChatInfoRepository.GetOne(c => c.Id == chatInfoId, cancellationToken: CancellationToken.None);
                        if (chatInfoForUpdate != null)
                        {
                            var cleanText = RemoveMarkdownFormatting(finalResponse);
                            var newTitle = cleanText.Length > 100 
                                ? cleanText.Substring(0, 100).Trim() + "..."
                                : cleanText.Trim();
                            
                            chatInfoForUpdate.Title = newTitle;
                            await scopedUnitOfWork.SaveChangesAsync(CancellationToken.None);
                        }
                    }

                    // Gửi signal hoàn thành streaming
                    await SendStreamCompleteToParticipants(deviceId, chatInfoId, chatCode, botMessageId, botMessageCode, userMessageId, userMessageCode, userId, cancellationToken);
                }
                catch (OperationCanceledException)
                {
                    _logger.LogInformation("Chat agent streaming was cancelled for user {UserId}", userId);
                }
                catch (ChatAgentTimeoutException timeoutEx)
                {
                    _logger.LogError(timeoutEx, "Chat agent streaming timed out after {TimeoutSeconds} seconds for user {UserId}", timeoutEx.TimeoutSeconds, userId);
                    
                    // Cập nhật MessageText của botChatMessage với thông tin timeout
                    try
                    {
                        string message = ChatMessageStatusType.FAILED_MESSAGE.ToString();

                        // Gửi error message qua SignalR
                        await SendStreamErrorToParticipants(deviceId, chatInfoId, chatCode, botMessageId, botMessageCode, userMessageId, userMessageCode, message, userId, CancellationToken.None);

                        var botMessageFromDb = await scopedChatMessageRepository.GetOne(m => m.Id == botMessageId, cancellationToken: CancellationToken.None);
                        if (botMessageFromDb != null)
                        {
                            botMessageFromDb.MessageText = message;
                            await scopedUnitOfWork.SaveChangesAsync(CancellationToken.None);
                        }
                    }
                    catch (Exception cleanupEx)
                    {
                        _logger.LogError(cleanupEx, "Error during cleanup after chat agent streaming timeout");
                    }
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Error in chat agent streaming for user {UserId}", userId);
                    
                    // Cập nhật MessageText của botChatMessage với thông tin lỗi
                    try
                    {
                        string message = ChatMessageStatusType.FAILED_MESSAGE.ToString();

                        // Gửi error message qua SignalR
                        await SendStreamErrorToParticipants(deviceId, chatInfoId, chatCode, botMessageId, botMessageCode, userMessageId, userMessageCode, message, userId, CancellationToken.None);

                        var botMessageFromDb = await scopedChatMessageRepository.GetOne(m => m.Id == botMessageId, cancellationToken: CancellationToken.None);
                        if (botMessageFromDb != null)
                        {
                            botMessageFromDb.MessageText = message;
                            await scopedUnitOfWork.SaveChangesAsync(CancellationToken.None);
                        }
                    }
                    catch (Exception cleanupEx)
                    {
                        _logger.LogError(cleanupEx, "Error during cleanup after chat agent streaming failure");
                    }
                }
            }

            private ulong? GetBotIdByTopic(int topic)
            {
                // Logic mapping Topic sang BotId
                // Topic 10 -> BotId = 1
                return topic switch
                {
                    (int)TopicType.MedicalSupport => 1,
                    (int)TopicType.DocumentTranslation => 2,
                    (int)TopicType.ProductInformation => 3,
                    (int)TopicType.FoodDiscovery => 4,
                    (int)TopicType.Chat => 5,
                    _ => 1 // Default bot
                };
            }



            private string RemoveMarkdownFormatting(string text)
            {
                if (string.IsNullOrEmpty(text))
                    return text;

                // Loại bỏ các ký tự markdown phổ biến
                var cleanText = text
                    // Headers (# ## ### etc.)
                    .Replace("###", "").Replace("##", "").Replace("#", "")
                    // Bold (**text** or __text__)
                    .Replace("**", "").Replace("__", "")
                    // Italic (*text* or _text_)
                    .Replace("*", "").Replace("_", "")
                    // Code blocks (```text```)
                    .Replace("```", "")
                    // Inline code (`text`)
                    .Replace("`", "")
                    // Blockquotes (> text)
                    .Replace("> ", "")
                    // Strikethrough (~~text~~)
                    .Replace("~~", "")
                    // Links [text](url) - chỉ giữ lại text
                    .Replace("](", " ").Replace("[", "").Replace(")", "")
                    // List markers
                    .Replace("- ", "").Replace("+ ", "").Replace("* ", "")
                    // Line breaks
                    .Replace("\n", " ").Replace("\r", " ")
                    // Multiple spaces thành single space
                    .Replace("  ", " ");

                // Loại bỏ numbered list (1. 2. 3. etc.)
                var lines = cleanText.Split(' ');
                var result = string.Join(" ", lines.Where(line => 
                    !System.Text.RegularExpressions.Regex.IsMatch(line.Trim(), @"^\d+\.$")));

                return result.Trim();
            }
        }
    }
} 