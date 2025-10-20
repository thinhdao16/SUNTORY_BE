using AutoMapper;
using CoreV2.Application.Repositories;
using CoreV2.Application.Repositories.Base;
using CoreV2.Application.Services;
using CoreV2.Domain.Entities;
using CoreV2.Domain.Models.Chat;
using CoreV2.Domain.Models.Common;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using static CoreV2.Domain.Constants.AppEnums;
using CoreV2.Application.Helpers;

namespace CoreV2.Application.Features.ChatUser.Commands
{
    public class UpdateMessageInChatRoomCommand : BaseFields, IRequest<ChatMessageListModel?>
    {
        public string MessageCode { get; set; } = string.Empty;
        public string MessageText { get; set; } = string.Empty;

        public class Handler : IRequestHandler<UpdateMessageInChatRoomCommand, ChatMessageListModel?>
        {
            private readonly IChatMessageRepository _chatMessageRepository;
            private readonly IChatInfoRepository _chatInfoRepository;
            private readonly IChatParticipantRepository _chatParticipantRepository;
            private readonly IUnitOfWork _unitOfWork;
            private readonly IMapper _mapper;
            private readonly IChatNotificationService _chatNotificationService;
            private readonly IRedisChatService _redisChatService;
            private readonly IRedisRoomChatService _redisRoomChatService;
            private readonly ILogger<Handler> _logger;
            private readonly Config _config;
            private readonly UrlHelper _urlHelper;

            public Handler(
                IChatMessageRepository chatMessageRepository,
                IChatInfoRepository chatInfoRepository,
                IChatParticipantRepository chatParticipantRepository,
                IUnitOfWork unitOfWork,
                IMapper mapper,
                IChatNotificationService chatNotificationService,
                IRedisChatService redisChatService,
                IRedisRoomChatService redisRoomChatService,
                ILogger<Handler> logger,
                IOptions<Config> config,
                UrlHelper urlHelper)
            {
                _chatMessageRepository = chatMessageRepository;
                _chatInfoRepository = chatInfoRepository;
                _chatParticipantRepository = chatParticipantRepository;
                _unitOfWork = unitOfWork;
                _mapper = mapper;
                _chatNotificationService = chatNotificationService;
                _redisChatService = redisChatService;
                _redisRoomChatService = redisRoomChatService;
                _logger = logger;
                _config = config.Value;
                _urlHelper = urlHelper;
            }

            public async Task<ChatMessageListModel?> Handle(UpdateMessageInChatRoomCommand request, CancellationToken cancellationToken)
            {
                // 1. Lấy message cần update
                var chatMessage = await _chatMessageRepository.GetOne(m =>
                    m.Code == request.MessageCode &&
                    m.UserId == request.UserId &&
                    m.DeleteDate == null,
                    includes: query => query.Include(cm => cm.ChatInfo),
                    cancellationToken: cancellationToken);
                if (chatMessage == null)
                {
                    throw new Exception("Message not found or you do not have permission to edit");
                }

                // 2. Lấy ChatInfo từ ChatMessage
                var chatInfo = chatMessage.ChatInfo;
                if (chatInfo == null)
                {
                    throw new Exception("Chat room not found");
                }

                // 3. Cập nhật nội dung tin nhắn
                chatMessage.MessageText = request.MessageText;
                chatMessage.IsEdited = 1;
                chatMessage.UpdateDate = DateTime.Now;
                chatMessage.UpdateUser = request.UserId;
                _chatMessageRepository.Update(chatMessage);

                // 4. Lưu thay đổi
                await _unitOfWork.SaveChangesAsync(cancellationToken);

                // 5. Lấy lại message đã cập nhật
                var messageFromDb = await _chatMessageRepository.GetOne(m =>
                    m.Id == chatMessage.Id,
                    includes: query => query.Include(cm => cm.User)
                                           .Include(cm => cm.ChatInfo)
                                           .Include(cm => cm.ChatAttachments.Where(ca => ca.DeleteDate == null))
                                           .Include(cm => cm.ChatMessageReactions)
                                               .ThenInclude(r => r.ReactionType)
                                           .Include(cm => cm.ChatMessageReactions)
                                               .ThenInclude(r => r.User)
                                           .Include(cm => cm.ReplyToMessage)
                                               .ThenInclude(rtm => rtm.User)
                                           .Include(cm => cm.ReplyToMessage)
                                               .ThenInclude(rtm => rtm.ChatAttachments.Where(ca => ca.DeleteDate == null)),
                    cancellationToken: cancellationToken);
                if (messageFromDb == null)
                {
                    return null;
                }

                var messageModel = _mapper.Map<ChatMessageListModel>(messageFromDb);

                if (messageFromDb.ReplyToMessage != null)
                {
                    messageModel.ReplyToMessageCode = messageFromDb.ReplyToMessage.Code;
                }

                if (!string.IsNullOrEmpty(messageModel.UserAvatar) && !messageModel.UserAvatar.StartsWith("http"))
                {
                    messageModel.UserAvatar = _urlHelper.BuildAvatarStorageUrl(_config.BaseUrl, messageModel.UserAvatar);
                }
                if (messageModel.ChatAttachments != null && messageModel.ChatAttachments.Count > 0)
                {
                    foreach (var attachment in messageModel.ChatAttachments)
                    {
                        if (!string.IsNullOrEmpty(attachment.FileUrl) && !attachment.FileUrl.StartsWith("http"))
                        {
                            attachment.FileUrl = _urlHelper.BuildFileChatStorageUrl(_config.BaseUrl, attachment.FileUrl);
                        }
                    }
                }

                // 6. Cập nhật tin nhắn trong Redis
                try
                {
                    await _redisChatService.UpdateMessageAsync(chatInfo.Code, messageModel, cancellationToken);
                    _logger.LogInformation($"Successfully updated message {messageModel.Id} (Code: {messageModel.Code}) in Redis for chat {chatInfo.Code}");
                    
                    // Cập nhật ReplyToMessage trong các message khác có reply đến message này
                    await UpdateReplyToMessageInRedisAsync(chatInfo.Code, messageModel, cancellationToken);
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, $"Failed to update message {messageModel.Id} (Code: {messageModel.Code}) in Redis for chat {chatInfo.Code}");
                }

                // 7. Kiểm tra xem message có phải là tin nhắn cuối cùng không, nếu có thì cập nhật LastMessageInfo
                if (chatInfo.Code != null)
                {
                    try
                    {
                        // Kiểm tra xem message được cập nhật có phải là tin nhắn cuối cùng trong chat room không
                        var isLastMessage = await IsLastMessageInChatAsync(chatInfo.Code, messageModel.Id, cancellationToken);
                        
                        if (isLastMessage)
                        {
                            messageModel.IsNotifyRoomChat = true;

                            await UpdateLastMessageInfoForAllUsersInChatAsync(chatInfo.Code, messageModel, cancellationToken);
                            _logger.LogInformation($"Updated LastMessageInfo for all users in chat {chatInfo.Code} as the updated message was the last message");
                        }
                        else
                        {
                            messageModel.IsNotifyRoomChat = false;
                            _logger.LogInformation($"Skipped updating LastMessageInfo as the updated message {messageModel.Id} is not the last message in chat {chatInfo.Code}");
                        }
                    }
                    catch (Exception ex)
                    {
                        _logger.LogError(ex, $"Error checking or updating LastMessageInfo for users in chat {chatInfo.Code}");
                        // Không throw exception vì đây không phải là lỗi nghiêm trọng
                    }
                }

                // Cập nhật FileUrl cho ChatAttachments trong ReplyToMessage
                if (messageModel.ReplyToMessage != null && messageModel.ReplyToMessage.ChatAttachments != null && messageModel.ReplyToMessage.ChatAttachments.Count > 0)
                {
                    foreach (var attachment in messageModel.ReplyToMessage.ChatAttachments)
                    {
                        if (!string.IsNullOrEmpty(attachment.FileUrl) && !attachment.FileUrl.StartsWith("http"))
                        {
                            attachment.FileUrl = _urlHelper.BuildFileChatStorageUrl(_config.BaseUrl, attachment.FileUrl);
                        }
                    }
                }

                // 8. Gửi notification cập nhật tin nhắn
                await _chatNotificationService.UpdateUserMessageInChatRoomAsync(chatInfo.Code, messageModel, cancellationToken);

                return messageModel;
            }

            /// <summary>
            /// Kiểm tra xem message có phải là tin nhắn cuối cùng trong chat room hay không
            /// </summary>
            private async Task<bool> IsLastMessageInChatAsync(string chatCode, ulong messageId, CancellationToken cancellationToken)
            {
                try
                {
                    // Lấy tin nhắn cuối cùng trong chat room (không bao gồm tin nhắn đã xóa)
                    var lastMessage = await _chatMessageRepository.GetOne(
                        filter: m => m.ChatInfo.Code == chatCode && m.DeleteDate == null,
                        orderBy: q => q.OrderByDescending(m => m.Id),
                        cancellationToken: cancellationToken
                    );

                    if (lastMessage == null)
                    {
                        _logger.LogWarning($"No last message found in chat {chatCode}");
                        return false;
                    }

                    // So sánh ID của tin nhắn hiện tại với tin nhắn cuối cùng
                    var isLastMessage = lastMessage.Id == messageId;
                    _logger.LogInformation($"Message {messageId} is last message in chat {chatCode}: {isLastMessage}");
                    
                    return isLastMessage;
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, $"Error checking if message {messageId} is last message in chat {chatCode}");
                    return false;
                }
            }

            /// <summary>
            /// Cập nhật ReplyToMessage trong Redis cho các message có reply đến message vừa được update
            /// </summary>
            private async Task UpdateReplyToMessageInRedisAsync(string chatCode, ChatMessageListModel updatedMessage, CancellationToken cancellationToken)
            {
                try
                {
                    // Lấy tất cả messages trong Redis chat room
                    var allMessages = await _redisChatService.GetMessagesAsync(chatCode, 0, int.MaxValue, null, cancellationToken);
                    
                    if (!allMessages.Any())
                    {
                        _logger.LogInformation($"No messages found in Redis for chat {chatCode}");
                        return;
                    }

                    // Tìm các messages có ReplyToMessage.Code trùng với message vừa được update
                    var messagesToUpdate = allMessages.Where(m => 
                        m.ReplyToMessage != null && 
                        m.ReplyToMessage.Code == updatedMessage.Code
                    ).ToList();

                    if (!messagesToUpdate.Any())
                    {
                        _logger.LogInformation($"No messages found with ReplyToMessage pointing to updated message {updatedMessage.Code} in chat {chatCode}");
                        return;
                    }

                    // Cập nhật ReplyToMessage.MessageText cho các messages này
                    var updateTasks = messagesToUpdate.Select(async message =>
                    {
                        try
                        {
                            // Cập nhật nội dung MessageText trong ReplyToMessage
                            if (message.ReplyToMessage != null)
                            {
                                message.ReplyToMessage.MessageText = updatedMessage.MessageText;
                                message.ReplyToMessage.IsEdited = updatedMessage.IsEdited;
                            }

                            // Cập nhật lại message trong Redis
                            await _redisChatService.UpdateMessageAsync(chatCode, message, cancellationToken);
                            _logger.LogInformation($"Updated ReplyToMessage content for message {message.Id} (Code: {message.Code}) in Redis for chat {chatCode}");
                        }
                        catch (Exception ex)
                        {
                            _logger.LogError(ex, $"Error updating ReplyToMessage for message {message.Id} (Code: {message.Code}) in Redis for chat {chatCode}");
                        }
                    });

                    await Task.WhenAll(updateTasks);
                    _logger.LogInformation($"Successfully updated ReplyToMessage content for {messagesToUpdate.Count} messages in Redis for chat {chatCode}");
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, $"Error updating ReplyToMessage content in Redis for chat {chatCode}");
                    // Không throw exception vì đây không phải là lỗi nghiêm trọng
                }
            }

            /// <summary>
            /// Cập nhật LastMessageInfo cho tất cả users trong chat room
            /// </summary>
            private async Task UpdateLastMessageInfoForAllUsersInChatAsync(string chatCode, ChatMessageListModel updatedMessage, CancellationToken cancellationToken)
            {
                try
                {
                    // Lấy danh sách participants của chat room
                    var participants = await _chatParticipantRepository.Get(
                        filter: cp => cp.ChatInfo.Code == chatCode && cp.DeleteDate == null,
                        includes: cp => cp.Include(c => c.ChatInfo)
                    ).ToListAsync(cancellationToken);

                    if (!participants.Any())
                    {
                        _logger.LogWarning($"No participants found for chat {chatCode}");
                        return;
                    }

                    // Cập nhật LastMessageInfo cho từng user
                    var updateTasks = participants.Select(async participant =>
                    {
                        try
                        {
                            var userId = participant.UserId;
                            if (userId == null)
                            {
                                _logger.LogWarning($"UserId is null for participant in chat {chatCode}");
                                return;
                            }

                            // Lấy danh sách room chats của user
                            var userRoomChats = await _redisRoomChatService.GetUserRoomChatsAsync(userId.Value, cancellationToken);
                            
                            // Tìm room chat tương ứng và cập nhật LastMessageInfo
                            var roomChatToUpdate = userRoomChats.FirstOrDefault(rc => rc.Code == chatCode);
                            if (roomChatToUpdate != null)
                            {
                                // Cập nhật LastMessageInfo với tin nhắn đã được cập nhật
                                roomChatToUpdate.LastMessageInfo = updatedMessage;
                                roomChatToUpdate.UpdateDate = DateTime.UtcNow;

                                // Cập nhật danh sách room chats của user
                                await _redisRoomChatService.UpdateUserRoomChatsAsync(userId.Value, userRoomChats, cancellationToken);
                                
                                _logger.LogInformation($"Updated LastMessageInfo for user {userId} in chat {chatCode} with updated message");
                            }
                            else
                            {
                                _logger.LogWarning($"Room chat {chatCode} not found in user {userId} room chats list");
                            }
                        }
                        catch (Exception ex)
                        {
                            _logger.LogError(ex, $"Error updating LastMessageInfo for user {participant.UserId} in chat {chatCode}");
                        }
                    });

                    await Task.WhenAll(updateTasks);
                    _logger.LogInformation($"Successfully updated LastMessageInfo for all users in chat {chatCode} with updated message");
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, $"Error updating LastMessageInfo for users in chat {chatCode}");
                    throw;
                }
            }
        }
    }
} 