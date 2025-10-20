using AutoMapper;
using CoreV2.Application.Repositories;
using CoreV2.Application.Repositories.Base;
using CoreV2.Application.Services;
using CoreV2.Domain.Entities;
using CoreV2.Domain.Models.Chat;
using CoreV2.Domain.Models.Organization;
using MediatR;
using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;
using CoreV2.Application.Helpers;
using CoreV2.Domain.Constants;
using CoreV2.Domain.Models.Common;
using static CoreV2.Domain.Constants.AppEnums;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using CoreV2.Application.Features.HealthSupport.Commands;
using CoreV2.Application.Helpers;

namespace CoreV2.Application.Features.ChatBot.Commands
{
    public class CreateChatCommand : BaseFields, IRequest<CreateChatResponseModel?>
    {
        public string? ChatCode { get; set; }
        
        public string? MessageText { get; set; } = "";

        public int? Topic { get; set; }

        public string Language { get; set; } = "en";
        
        public List<MediaCreateChatModel>? Files { get; set; }

        public class CreateChatCommandHandler : BaseFields, IRequestHandler<CreateChatCommand, CreateChatResponseModel?>
        {
            private readonly IChatMessageRepository _chatMessageRepository;
            private readonly IChatInfoRepository _chatInfoRepository;
            private readonly IChatParticipantRepository _chatParticipantRepository;
            private readonly IChatAttachmentRepository _chatAttachmentRepository;
            private readonly IDeviceRepository _deviceRepository;
            private readonly IUnitOfWork _unitOfWork;
            private readonly IMapper _mapper;
            private readonly IChatNotificationService _chatNotificationService;
            private readonly ILogger<CreateChatCommandHandler> _logger;
            private readonly Config _config;
            private readonly IMediator _mediator;
            private readonly UrlHelper _urlHelper;

            public CreateChatCommandHandler(
                IChatMessageRepository chatMessageRepository,
                IChatInfoRepository chatInfoRepository,
                IChatParticipantRepository chatParticipantRepository,
                IChatAttachmentRepository chatAttachmentRepository,
                IDeviceRepository deviceRepository,
                IUnitOfWork unitOfWork,
                IMapper mapper,
                IChatNotificationService chatNotificationService,
                ILogger<CreateChatCommandHandler> logger,
                IOptions<Config> config,
                IMediator mediator,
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
                _urlHelper = urlHelper;
            }

            public async Task<CreateChatResponseModel?> Handle(CreateChatCommand request, CancellationToken cancellationToken)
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

                // 5. Tạo ChatMessage reply từ Bot
                if (chatInfo.Topic.HasValue)
                {
                    var botId = GetBotIdByTopic(chatInfo.Topic.Value);
                    if (botId.HasValue)
                    {
                        // Tạo nội dung bot response dựa trên Topic
                        string botResponseText = await GenerateBotResponseAsync(chatInfo, request, cancellationToken);

                        var botChatMessage = new ChatMessage
                        {
                            Code = Guid.NewGuid().ToString(),
                            BotInfoId = botId.Value,
                            MessageText = botResponseText,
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

                        // Cập nhật Title của ChatInfo bằng 100 ký tự đầu tiên của botResponseText
                        if (!string.IsNullOrEmpty(botResponseText))
                        {
                            // Loại bỏ markdown trước khi tạo title
                            var cleanText = RemoveMarkdownFormatting(botResponseText);
                            var newTitle = cleanText.Length > 100 
                                ? cleanText.Substring(0, 100).Trim() + "..."
                                : cleanText.Trim();
                            
                            chatInfo.Title = newTitle;
                        }
                    }
                }

                await _unitOfWork.SaveChangesAsync(cancellationToken);

                // Lấy thông tin user message đã lưu với đầy đủ thông tin để trả về
                var userMessageFromDb = await _chatMessageRepository.GetOne(m => 
                    m.Id == userChatMessage.Id,
                    includes: query => query.Include(cm => cm.User)
                                           .Include(cm => cm.ChatInfo)
                                           .Include(cm => cm.ChatAttachments.Where(ca => ca.DeleteDate == null)),
                    cancellationToken: cancellationToken);

                // Xử lý SignalR và notification sau khi đã lưu thành công
                if (chatInfo.Topic.HasValue)
                {
                    var botId = GetBotIdByTopic(chatInfo.Topic.Value);
                    if (botId.HasValue)
                    {
                        // Tìm bot message vừa tạo để gửi notification
                        var botMessage = await _chatMessageRepository.GetOne(m => 
                            m.ChatInfoId == chatInfo.Id && 
                            m.BotInfoId == botId.Value && 
                            m.ReplyToMessageId == userChatMessage.Id,
                            includes: query => query.Include(cm => cm.ChatInfo)
                                                   .Include(cm => cm.BotInfo),
                            cancellationToken: cancellationToken);

                        if (botMessage != null && userMessageFromDb != null)
                        {
                            var messageModel = _mapper.Map<ChatMessageListModel>(botMessage);

                            // Format BotAvatarUrl với BaseUrl và Constants.AvatarStorage
                            if (!string.IsNullOrEmpty(messageModel.BotAvatarUrl) && !messageModel.BotAvatarUrl.StartsWith("http"))
                            {
                                messageModel.BotAvatarUrl = _urlHelper.BuildAvatarStorageUrl(_config.BaseUrl, messageModel.BotAvatarUrl);
                            }

                            // Format AvatarUrl trong BotInfo object
                            if (messageModel.BotInfo != null && !string.IsNullOrEmpty(messageModel.BotInfo.AvatarUrl) && !messageModel.BotInfo.AvatarUrl.StartsWith("http"))
                            {
                                messageModel.BotInfo.AvatarUrl = _urlHelper.BuildAvatarStorageUrl(_config.BaseUrl, messageModel.BotInfo.AvatarUrl);
                            }

                            // Tạo user message model từ database record
                            var userChatMessageModel = _mapper.Map<ChatMessageListModel>(userMessageFromDb);
                            
                            // Format UserAvatar nếu cần
                            if (!string.IsNullOrEmpty(userChatMessageModel.UserAvatar) && !userChatMessageModel.UserAvatar.StartsWith("http"))
                            {
                                userChatMessageModel.UserAvatar = _urlHelper.BuildAvatarStorageUrl(_config.BaseUrl, userChatMessageModel.UserAvatar);
                            }

                            // Format FileUrl của ChatAttachments
                            if (userChatMessageModel.ChatAttachments != null && userChatMessageModel.ChatAttachments.Count > 0)
                            {
                                foreach (var attachment in userChatMessageModel.ChatAttachments)
                                {
                                    if (!string.IsNullOrEmpty(attachment.FileUrl) && !attachment.FileUrl.StartsWith("http"))
                                    {
                                        attachment.FileUrl = _urlHelper.BuildFileChatStorageUrl(_config.BaseUrl, attachment.FileUrl);
                                    }
                                }
                            }

                            // Gán userChatMessage vào bot message
                            messageModel.UserChatMessage = userChatMessageModel;

                            // Gửi thông báo SignalR cho các thành viên dựa vào Device
                            await SendNotificationToParticipants(chatInfo.Id, messageModel, cancellationToken);
                        }
                    }
                }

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

            private async Task<string> GenerateBotResponseAsync(ChatInfo chatInfo, CreateChatCommand request, CancellationToken cancellationToken)
            {
                try
                {
                    int topic = chatInfo.Topic.Value;
                    
                    return topic switch
                        {
                            (int)TopicType.MedicalSupport => await _mediator.Send(new HealthAnalysisSupportCommand
                            {
                                UserMessage = request.MessageText,
                                Files = request.Files,
                                UserId = request.UserId,
                                Language = request.Language,
                                ChatInfo = chatInfo
                            }, cancellationToken),
                            
                            (int)TopicType.DocumentTranslation => await _mediator.Send(new DocumentTranslationCommand
                            {
                                UserMessage = request.MessageText,
                                Files = request.Files,
                                UserId = request.UserId,
                                Language = request.Language,
                                ChatInfo = chatInfo
                            }, cancellationToken),
                            (int)TopicType.ProductInformation => await _mediator.Send(new HealthAnalysisSupportCommand
                            {
                                UserMessage = request.MessageText,
                                Files = request.Files,
                                UserId = request.UserId,
                                Language = request.Language,
                                ChatInfo = chatInfo
                            }, cancellationToken),
                            (int)TopicType.FoodDiscovery => await _mediator.Send(new FoodConsultationCommand
                            {
                                UserMessage = request.MessageText,
                                Files = request.Files,
                                UserId = request.UserId,
                                Language = request.Language,
                                ChatInfo = chatInfo
                            }, cancellationToken),
                            (int)TopicType.Chat => await _mediator.Send(new ChatAgentCommand
                            {
                                UserMessage = request.MessageText,
                                Files = request.Files,
                                UserId = request.UserId,
                                Language = request.Language,
                                ChatInfo = chatInfo
                            }, cancellationToken),
                            
                            _ => "Topic not found!"
                        };
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Error generating bot response for topic {Topic}", request.Topic);
                    return "Sorry, there was an error processing your request. Please try again later.";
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

            private async Task SendNotificationToParticipants(ulong chatInfoId, ChatMessageListModel message, CancellationToken cancellationToken)
            {
                try
                {
                    // Lấy danh sách participants
                    var participants = await _chatParticipantRepository.Get(p => 
                        p.ChatInfoId == chatInfoId && 
                        p.DeleteDate == null && 
                        p.UserId.HasValue).ToListAsync(cancellationToken);

                    foreach (var participant in participants)
                    {
                        if (participant.UserId.HasValue && participant.UserId.Value != message.UserId)
                        {
                            // Lấy device của user để gửi thông báo
                            var devices = await _deviceRepository.Get(d => 
                                d.UserId == participant.UserId.Value && 
                                d.Status == Convert.ToInt32(AppEnums.NormalStatus.Active)).ToListAsync(cancellationToken);

                            foreach (var device in devices)
                            {
                                // User đang online, message đã được gửi qua group
                                _logger.LogInformation($"User {participant.UserId.Value} is online via SignalR");

                                // Gửi message qua SignalR tới tất cả thành viên trong chat
                                await _chatNotificationService.SendMessageAsync(device.DeviceId, message, cancellationToken);

                                if (!string.IsNullOrEmpty(device.FirebaseToken))
                                {
                                    // TODO: Gửi push notification qua Firebase cho user offline
                                    _logger.LogInformation($"Sending push notification to user {participant.UserId.Value}");
                                }
                            }
                        }
                    }
                }
                catch (Exception ex)
                {
                    // Log error but don't fail the main operation
                    _logger.LogError($"Error sending notifications: {ex.Message}");
                }
            }
        }
    }
} 