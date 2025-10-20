using CoreV2.Application.Repositories;
using CoreV2.Application.Repositories.Base;
using CoreV2.Application.Services;
using CoreV2.Domain.Entities;
using CoreV2.Domain.Models.Chat;
using CoreV2.Domain.Models.Common;
using CoreV2.Domain.Constants;
using static CoreV2.Domain.Constants.AppEnums;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using AutoMapper;
using CoreV2.Domain.Entities;
using CoreV2.Application.Helpers;

namespace CoreV2.Infrastructure.Services
{
    public class ChatMessageBatchProcessor : IChatMessageBatchProcessor
    {
        private readonly IChatMessageQueueService _queueService;
        private readonly IChatMessageRepository _chatMessageRepository;
        private readonly IChatInfoRepository _chatInfoRepository;
        private readonly IChatParticipantRepository _chatParticipantRepository;
        private readonly IChatAttachmentRepository _chatAttachmentRepository;
        private readonly IUnitOfWork _unitOfWork;
        private readonly IMapper _mapper;
        private readonly ILogger<ChatMessageBatchProcessor> _logger;
        private readonly Config _config;
        private readonly IRedisChatService _redisChatService;
        private readonly IRedisRoomChatService _redisRoomChatService;
        private readonly INotificationCountService _notificationCountService;
        private readonly int _batchSize;
        private readonly int _maxRetryCount;
        private readonly UrlHelper _urlHelper;

        public ChatMessageBatchProcessor(
            IChatMessageQueueService queueService,
            IChatMessageRepository chatMessageRepository,
            IChatInfoRepository chatInfoRepository,
            IChatParticipantRepository chatParticipantRepository,
            IChatAttachmentRepository chatAttachmentRepository,
            IUnitOfWork unitOfWork,
            IMapper mapper,
            ILogger<ChatMessageBatchProcessor> logger,
            IOptions<Config> config,
            IRedisChatService redisChatService,
            IRedisRoomChatService redisRoomChatService,
            INotificationCountService notificationCountService,
            UrlHelper urlHelper)
        {
            _queueService = queueService;
            _chatMessageRepository = chatMessageRepository;
            _chatInfoRepository = chatInfoRepository;
            _chatParticipantRepository = chatParticipantRepository;
            _chatAttachmentRepository = chatAttachmentRepository;
            _unitOfWork = unitOfWork;
            _mapper = mapper;
            _logger = logger;
            _config = config.Value;
            _redisChatService = redisChatService;
            _redisRoomChatService = redisRoomChatService;
            _notificationCountService = notificationCountService;
            _batchSize = 50; // Xử lý 50 tin nhắn mỗi batch
            _maxRetryCount = 3; // Tối đa 3 lần retry
            _urlHelper = urlHelper;
        }

        public async Task ProcessBatchAsync(CancellationToken cancellationToken = default)
        {
            try
            {
                var messages = new List<ChatMessageQueueModel>();
                
                // Lấy tin nhắn từ queue theo batch size
                for (int i = 0; i < _batchSize; i++)
                {
                    var message = await _queueService.DequeueMessageAsync(cancellationToken);
                    if (message == null)
                        break;
                    
                    messages.Add(message);
                }

                if (messages.Count == 0)
                {
                    //_logger.LogInformation("No messages in queue to process");
                    return;
                }

                _logger.LogInformation($"Processing batch of {messages.Count} messages");

                var successCount = 0;
                var errorCount = 0;
                var failedMessages = new List<ChatMessageQueueModel>();

                // Xử lý tất cả tin nhắn trong batch
                try
                {
                    await ProcessBatchMessagesAsync(messages, cancellationToken);
                    successCount = messages.Count;
                    _logger.LogInformation($"Successfully processed all {messages.Count} messages in batch");
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Error processing batch messages");
                    
                    // Nếu batch processing thất bại, đưa tất cả tin nhắn trở lại queue
                    foreach (var message in messages)
                    {
                        if (message.RetryCount < _maxRetryCount)
                        {
                            message.RetryCount++;
                            message.ErrorMessage = ex.Message;
                            await _queueService.EnqueueMessageAsync(message, cancellationToken);
                            _logger.LogWarning($"Re-queued message for chat {message.ChatCode} (retry {message.RetryCount}/{_maxRetryCount})");
                        }
                        else
                        {
                            _logger.LogError($"Message for chat {message.ChatCode} exceeded max retry count ({_maxRetryCount})");
                        }
                    }
                    errorCount = messages.Count;
                }

                _logger.LogInformation($"Batch processing completed: {successCount} successful, {errorCount} failed");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error in batch processing");
            }
        }

        private async Task ProcessBatchMessagesAsync(List<ChatMessageQueueModel> messages, CancellationToken cancellationToken)
        {
            // Dictionary để cache ChatInfo và Participant để tránh query DB nhiều lần
            var chatInfoCache = new Dictionary<string, ChatInfo>();
            var participantCache = new Dictionary<string, ChatParticipant>();
            var replyMessageCache = new Dictionary<string, ChatMessage>();
            
            // Danh sách các entity cần lưu
            var chatMessages = new List<ChatMessage>();
            var chatAttachments = new List<ChatAttachment>();
            var chatInfoUpdates = new List<ChatInfo>();
            var participantUpdates = new List<ChatParticipant>();

            // 1. Pre-load tất cả ChatInfo và Participant cần thiết
            var chatCodes = messages.Select(m => m.ChatCode).Distinct().ToList();
            var chatInfosQuery = _chatInfoRepository.Get(c => 
                chatCodes.Contains(c.Code) && c.DeleteDate == null);
            var chatInfos = await chatInfosQuery.ToListAsync(cancellationToken);

            foreach (var chatInfo in chatInfos)
            {
                chatInfoCache[chatInfo.Code] = chatInfo;
            }

            var userIds = messages.Select(m => m.UserId).Distinct().ToList();
            var chatInfoIds = chatInfos.Select(c => c.Id).ToList();
            var participantsQuery = _chatParticipantRepository.Get(p => 
                chatInfoIds.Contains(p.ChatInfoId) && 
                p.Status == Convert.ToInt32(AppEnums.NormalStatus.Active) &&
                p.DeleteDate == null);
            var participants = await participantsQuery.ToListAsync(cancellationToken);

            foreach (var participant in participants)
            {
                var key = $"{participant.ChatInfoId}_{participant.UserId}";
                participantCache[key] = participant;
            }

            // 2. Pre-load ReplyToMessage nếu cần
            var replyMessageIds = messages.Where(m => m.ReplyToMessageId != null)
                                          .Select(m => m.ReplyToMessageId)
                                          .Distinct()
                                          .ToList();

            if (replyMessageIds.Any())
            {
                var replyMessagesQuery = _chatMessageRepository.Get(m => 
                    replyMessageIds.Contains(m.Id) && m.DeleteDate == null);
                var replyMessages = await replyMessagesQuery.ToListAsync(cancellationToken);

                foreach (var replyMessage in replyMessages)
                {
                    replyMessageCache[replyMessage.Id.ToString()] = replyMessage;
                }
            }

            // 3. Xử lý từng tin nhắn
            foreach (var message in messages)
            {
                // Kiểm tra ChatInfo
                if (!chatInfoCache.TryGetValue(message.ChatCode, out var chatInfo))
                {
                    throw new Exception($"Chat room {message.ChatCode} not found");
                }

                // Kiểm tra Participant
                var participantKey = $"{chatInfo.Id}_{message.UserId}";
                if (!participantCache.TryGetValue(participantKey, out var participant))
                {
                    throw new Exception($"User {message.UserId} is not a member of chat room {message.ChatCode}");
                }

                // Xác định message type
                int messageType = message.Files != null && message.Files.Count > 0 
                    ? Convert.ToInt32(AppEnums.MessageType.File)
                    : Convert.ToInt32(AppEnums.MessageType.Text);

                // Lấy ReplyToMessage
                ChatMessage? replyToMessage = null;
                if (message.ReplyToMessageId != null)
                {
                    if (!replyMessageCache.TryGetValue(message.ReplyToMessageId.Value.ToString(), out replyToMessage))
                    {
                        throw new Exception($"Reply message {message.ReplyToMessageId} not found or not in this chat room");
                    }
                }

                // Tạo ChatMessage
                var chatMessage = new ChatMessage
                {
                    Code = message.MessageId, // Sử dụng MessageId từ queue thay vì tạo mới
                    UserId = message.UserId,
                    MessageText = message.MessageText,
                    MessageType = messageType,
                    SenderType = Convert.ToInt32(AppEnums.SenderType.User),
                    HasAttachment = (sbyte)(message.Files?.Count > 0 ? 1 : 0),
                    IsRead = 0,
                    ReplyToMessage = replyToMessage,
                    Status = Convert.ToInt32(AppEnums.NormalStatus.Active),
                    ChatInfo = chatInfo,
                    CreateDate = DateTime.Now,
                    CreateUser = message.UserId
                };

                chatMessages.Add(chatMessage);

                // Tạo ChatAttachment nếu có files
                if (message.Files?.Count > 0)
                {
                    foreach (var file in message.Files)
                    {
                        var attachment = new ChatAttachment
                        {
                            ChatMessage = chatMessage,
                            FileUrl = file.Name,
                            FileName = file.Name,
                            FileType = FileHelper.GetFileTypeFromExtension(file.Name),
                            CreateDate = DateTime.Now,
                            CreateUser = message.UserId
                        };
                        
                        chatAttachments.Add(attachment);
                    }
                }

                // Cập nhật LastMessage cho ChatInfo
                chatInfo.LastMessage = chatMessage;
                chatInfo.UpdateDate = DateTime.Now;
                chatInfo.UpdateUser = message.UserId;
                chatInfoUpdates.Add(chatInfo);

                // Cập nhật LastReadMessage cho ChatParticipant
                participant.LastReadMessage = chatMessage;
                participant.UpdateDate = DateTime.Now;
                participant.UpdateUser = message.UserId;
                participantUpdates.Add(participant);
            }

            // 4. Thêm tất cả entities vào repositories
            foreach (var chatMessage in chatMessages)
            {
                _chatMessageRepository.Add(chatMessage);
            }

            foreach (var attachment in chatAttachments)
            {
                _chatAttachmentRepository.Add(attachment);
            }

            foreach (var chatInfo in chatInfoUpdates)
            {
                _chatInfoRepository.Update(chatInfo);
            }

            foreach (var participant in participantUpdates)
            {
                _chatParticipantRepository.Update(participant);
            }

            // 5. Lưu tất cả thay đổi một lần duy nhất
            await _unitOfWork.SaveChangesAsync(cancellationToken);

            // 6. Reload các entity để lấy ID đã được tạo từ database
            await ReloadEntitiesWithGeneratedIdsAsync(chatMessages, chatAttachments, cancellationToken);

            // 6.5. Format FileUrl cho ChatAttachment trước khi cập nhật Redis
            FormatChatAttachmentFileUrls(chatAttachments);

            // 7. Cập nhật Redis với các tin nhắn đã lưu thành công (với ID chính xác)
            await UpdateRedisWithSavedMessagesAsync(chatMessages, chatAttachments, cancellationToken);

            // 8. Cập nhật LastMessageInfo cho RoomChat của từng user
            await UpdateUserRoomChatsLastMessageAsync(chatMessages, participantCache, cancellationToken);

            // 9. Gửi notification counts cho tất cả users liên quan đến các tin nhắn
            await SendNotificationCountsToRelatedUsersAsync(chatMessages, participantCache, cancellationToken);

            _logger.LogInformation($"Successfully processed batch of {messages.Count} messages with single SaveChanges call");
        }


        /// <summary>
        /// Reload các entity để lấy ID đã được tạo từ database
        /// </summary>
        private async Task ReloadEntitiesWithGeneratedIdsAsync(List<ChatMessage> chatMessages, List<ChatAttachment> chatAttachments, CancellationToken cancellationToken)
        {
            try
            {
                // Reload ChatMessage entities để lấy ID đã được tạo
                var chatMessageCodes = chatMessages.Select(m => m.Code).ToList();
                var reloadedMessages = await _chatMessageRepository.Get(m => 
                    chatMessageCodes.Contains(m.Code) && m.DeleteDate == null)
                    .Include(m => m.User)
                    .Include(m => m.BotInfo)
                    .Include(m => m.ChatInfo)
                    .Include(m => m.ChatAttachments.Where(ca => ca.DeleteDate == null))
                    .Include(m => m.ChatMessageReactions.Where(r => r.DeleteDate == null))
                        .ThenInclude(r => r.ReactionType)
                    .Include(m => m.ChatMessageReactions.Where(r => r.DeleteDate == null))
                        .ThenInclude(r => r.User)
                    .Include(m => m.ReplyToMessage)
                        .ThenInclude(rtm => rtm.User)
                    .Include(m => m.ReplyToMessage)
                        .ThenInclude(rtm => rtm.ChatAttachments.Where(ca => ca.DeleteDate == null))
                    .ToListAsync(cancellationToken);

                // Cập nhật ID cho các ChatMessage trong memory
                foreach (var chatMessage in chatMessages)
                {
                    var reloadedMessage = reloadedMessages.FirstOrDefault(rm => rm.Code == chatMessage.Code);
                    if (reloadedMessage != null)
                    {
                        chatMessage.Id = reloadedMessage.Id;
                        chatMessage.User = reloadedMessage.User;
                        chatMessage.BotInfo = reloadedMessage.BotInfo;
                        chatMessage.ChatInfo = reloadedMessage.ChatInfo;
                        chatMessage.ReplyToMessage = reloadedMessage.ReplyToMessage;
                        chatMessage.ChatAttachments = reloadedMessage.ChatAttachments;
                        chatMessage.ChatMessageReactions = reloadedMessage.ChatMessageReactions;
                    }
                }

                // Reload ChatAttachment entities để lấy ID đã được tạo
                var chatMessageIds = chatMessages.Select(m => m.Id).ToList();
                var reloadedAttachments = await _chatAttachmentRepository.Get(a => 
                    chatMessageIds.Contains(a.ChatMessageId) && a.DeleteDate == null)
                    .ToListAsync(cancellationToken);

                // Cập nhật ID cho các ChatAttachment trong memory
                foreach (var attachment in chatAttachments)
                {
                    var reloadedAttachment = reloadedAttachments.FirstOrDefault(ra => 
                        ra.ChatMessageId == attachment.ChatMessageId &&
                        ra.FileName == attachment.FileName &&
                        ra.FileUrl == attachment.FileUrl);
                    if (reloadedAttachment != null)
                    {
                        attachment.Id = reloadedAttachment.Id;
                    }
                }

                _logger.LogInformation($"Successfully reloaded {chatMessages.Count} messages and {chatAttachments.Count} attachments with generated IDs");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error reloading entities with generated IDs");
                throw;
            }
        }

        /// <summary>
        /// Cập nhật Redis với các tin nhắn đã lưu thành công vào DB
        /// </summary>
        private async Task UpdateRedisWithSavedMessagesAsync(List<ChatMessage> chatMessages, List<ChatAttachment> chatAttachments, CancellationToken cancellationToken)
        {
            try
            {
                // Nhóm attachments theo ChatMessageId để dễ truy cập
                var attachmentsByMessageId = chatAttachments
                    .GroupBy(a => a.ChatMessageId)
                    .ToDictionary(g => g.Key, g => g.ToList());

                // Nhóm tin nhắn theo ChatCode để lưu vào Redis
                var messagesByChatCode = chatMessages
                    .GroupBy(m => m.ChatInfo?.Code)
                    .Where(g => !string.IsNullOrEmpty(g.Key))
                    .ToDictionary(g => g.Key!, g => g.ToList());

                foreach (var chatCodeGroup in messagesByChatCode)
                {
                    var chatCode = chatCodeGroup.Key;
                    var messages = chatCodeGroup.Value;

                    foreach (var chatMessage in messages)
                    {
                        try
                        {
                            // Sử dụng AutoMapper để tạo ChatMessageListModel thay vì tạo thủ công
                            var messageModel = _mapper.Map<ChatMessageListModel>(chatMessage);

                            // Kiểm tra xem tin nhắn đã tồn tại trong Redis chưa
                            var existingMessage = await _redisChatService.GetMessageAsync(chatCode, "", chatMessage.Code, cancellationToken);
                            
                            bool success;
                            if (existingMessage != null)
                            {
                                // Nếu tin nhắn đã tồn tại, cập nhật lại với thông tin mới từ DB
                                success = await _redisChatService.UpdateMessageAsync(chatCode, messageModel, cancellationToken);
                                if (success)
                                {
                                    _logger.LogInformation($"Successfully updated existing message {chatMessage.Id} (Code: {chatMessage.Code}) in Redis for chat {chatCode}");
                                }
                                else
                                {
                                    _logger.LogWarning($"Failed to update existing message {chatMessage.Id} (Code: {chatMessage.Code}) in Redis for chat {chatCode}");
                                }
                            }
                            else
                            {
                                // Nếu tin nhắn chưa tồn tại, tạo mới
                                success = await _redisChatService.SaveMessageAsync(chatCode, messageModel, cancellationToken);
                                if (success)
                                {
                                    _logger.LogInformation($"Successfully saved new message {chatMessage.Id} (Code: {chatMessage.Code}) to Redis for chat {chatCode}");
                                }
                                else
                                {
                                    _logger.LogWarning($"Failed to save new message {chatMessage.Id} (Code: {chatMessage.Code}) to Redis for chat {chatCode}");
                                }
                            }
                        }
                        catch (Exception ex)
                        {
                            _logger.LogError(ex, $"Error processing message {chatMessage.Id} (Code: {chatMessage.Code}) for Redis in chat {chatCode}");
                        }
                    }
                }

                _logger.LogInformation($"Completed Redis update for {chatMessages.Count} messages across {messagesByChatCode.Count} chat rooms");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating Redis with saved messages");
            }
        }

        /// <summary>
        /// Format FileUrl cho ChatAttachment trước khi cập nhật Redis
        /// </summary>
        private void FormatChatAttachmentFileUrls(List<ChatAttachment> chatAttachments)
        {
            foreach (var attachment in chatAttachments)
            {
                attachment.FileUrl = _urlHelper.BuildFileChatStorageUrl(_config.BaseUrl, attachment.FileUrl);
            }
        }

        /// <summary>
        /// Cập nhật LastMessageInfo cho RoomChat chat:user:{userId}:rooms của từng user có trong RoomChat đó
        /// </summary>
        private async Task UpdateUserRoomChatsLastMessageAsync(List<ChatMessage> chatMessages, Dictionary<string, ChatParticipant> participantCache, CancellationToken cancellationToken)
        {
            try
            {
                // Nhóm tin nhắn theo ChatInfo để xử lý từng room chat
                var messagesByChat = chatMessages
                    .GroupBy(m => m.ChatInfo?.Id)
                    .Where(g => g.Key.HasValue)
                    .ToDictionary(g => g.Key!.Value, g => g.OrderByDescending(m => m.CreateDate).First());

                foreach (var chatGroup in messagesByChat)
                {
                    var chatInfoId = chatGroup.Key;
                    var lastMessage = chatGroup.Value;
                    var chatCode = lastMessage.ChatInfo?.Code;

                    if (string.IsNullOrEmpty(chatCode))
                    {
                        _logger.LogWarning($"ChatCode is null for ChatInfo ID {chatInfoId}");
                        continue;
                    }

                    // Lấy danh sách participants của chat room này từ cache
                    var chatParticipants = participantCache.Values
                        .Where(p => p.ChatInfoId == chatInfoId)
                        .ToList();

                    if (!chatParticipants.Any())
                    {
                        _logger.LogWarning($"No participants found for chat {chatCode}");
                        continue;
                    }

                    // Map tin nhắn cuối cùng thành ChatMessageListModel
                    var lastMessageModel = _mapper.Map<ChatMessageListModel>(lastMessage);

                    // Cập nhật LastMessageInfo cho từng user
                    var updateTasks = chatParticipants.Select(async participant =>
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
                                roomChatToUpdate.LastMessageInfo = lastMessageModel;
                                roomChatToUpdate.UpdateDate = DateTime.UtcNow;

                                // Cập nhật danh sách room chats của user
                                await _redisRoomChatService.UpdateUserRoomChatsAsync(userId.Value, userRoomChats, cancellationToken);
                                
                                _logger.LogInformation($"Updated LastMessageInfo for user {userId} in chat {chatCode}");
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

                    // Thực hiện tất cả các task cập nhật đồng thời
                    await Task.WhenAll(updateTasks);
                }

                _logger.LogInformation($"Completed updating LastMessageInfo for user room chats across {messagesByChat.Count} chat rooms");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating LastMessageInfo for user room chats");
            }
        }

        /// <summary>
        /// Gửi notification counts cho tất cả users liên quan đến các tin nhắn đã xử lý
        /// </summary>
        private async Task SendNotificationCountsToRelatedUsersAsync(List<ChatMessage> chatMessages, Dictionary<string, ChatParticipant> participantCache, CancellationToken cancellationToken)
        {
            try
            {
                // Lấy tất cả user IDs liên quan đến các tin nhắn
                var relatedUserIds = new HashSet<ulong>();

                // Thêm users có tin nhắn trong batch
                foreach (var message in chatMessages)
                {
                    if (message.UserId.HasValue)
                    {
                        relatedUserIds.Add(message.UserId.Value);
                    }
                }

                // Thêm tất cả participants của các chat rooms liên quan
                var chatInfoIds = chatMessages.Where(m => m.ChatInfo?.Id != null)
                                              .Select(m => m.ChatInfo!.Id)
                                              .Distinct()
                                              .ToList();

                foreach (var participant in participantCache.Values)
                {
                    if (chatInfoIds.Contains(participant.ChatInfoId) && participant.UserId.HasValue)
                    {
                        relatedUserIds.Add(participant.UserId.Value);
                    }
                }

                if (relatedUserIds.Any())
                {
                    // Gửi notification counts cho tất cả users liên quan
                    await _notificationCountService.SendNotificationCountsToUsersAsync(relatedUserIds, cancellationToken);
                    
                    _logger.LogInformation($"Sent notification counts to {relatedUserIds.Count} users related to processed messages");
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error sending notification counts to related users");
            }
        }
    }
} 