using CoreV2.Application.Services;
using CoreV2.Application.Repositories;
using CoreV2.Domain.Models.Chat;
using CoreV2.Domain.Constants;
using Microsoft.Extensions.Logging;
using Microsoft.EntityFrameworkCore;
using AutoMapper;
using Microsoft.Extensions.Options;
using CoreV2.Domain.Models.Common;
using CoreV2.Application.Helpers;

namespace CoreV2.Infrastructure.Services
{
    public class ChatSyncService : IChatSyncService
    {
        private readonly IChatInfoRepository _chatInfoRepository;
        private readonly IChatParticipantRepository _chatParticipantRepository;
        private readonly IChatMessageRepository _chatMessageRepository;
        private readonly IRedisRoomChatService _redisRoomChatService;
        private readonly IRedisChatService _redisChatService;
        private readonly IMapper _mapper;
        private readonly ILogger<ChatSyncService> _logger;
        private readonly Config _config;
        private readonly UrlHelper _urlHelper;

        public ChatSyncService(
            IChatInfoRepository chatInfoRepository,
            IChatParticipantRepository chatParticipantRepository,
            IChatMessageRepository chatMessageRepository,
            IRedisRoomChatService redisRoomChatService,
            IRedisChatService redisChatService,
            IMapper mapper,
            ILogger<ChatSyncService> logger,
            IOptions<Config> config,
            UrlHelper urlHelper)
        {
            _chatInfoRepository = chatInfoRepository;
            _chatParticipantRepository = chatParticipantRepository;
            _chatMessageRepository = chatMessageRepository;
            _redisRoomChatService = redisRoomChatService;
            _redisChatService = redisChatService;
            _mapper = mapper;
            _logger = logger;
            _config = config.Value;
            _urlHelper = urlHelper;
        }

        public async Task SyncRoomChatOnNewMessageAsync(string chatCode, ChatMessageListModel message, CancellationToken cancellationToken = default)
        {
            try
            {
                // Lưu tin nhắn vào Redis
                await _redisChatService.SaveMessageAsync(chatCode, message, cancellationToken);

                // Cập nhật thông tin tin nhắn cuối cùng trong room chat
                await _redisRoomChatService.UpdateLastMessageAsync(chatCode, message, cancellationToken);

                // Lấy danh sách participants của room chat
                var participants = await _chatParticipantRepository.Get(
                    filter: cp => cp.ChatInfo.Code == chatCode && cp.DeleteDate == null,
                    includes: cp => cp.Include(c => c.ChatInfo)
                ).ToListAsync(cancellationToken);

                // Cập nhật số tin nhắn chưa đọc cho tất cả participants (trừ người gửi)
                foreach (var participant in participants)
                {
                    if (participant.UserId != message.UserId)
                    {
                        var currentUnreadCount = await _redisRoomChatService.GetUnreadCountForUserAsync(chatCode, participant.UserId ?? 0, cancellationToken);
                        await _redisRoomChatService.UpdateUnreadCountForUserWithNotificationAsync(chatCode, participant.UserId ?? 0, currentUnreadCount + 1, cancellationToken);
                    }
                }

                _logger.LogInformation($"Synced room chat {chatCode} on new message {message.Id}");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error syncing room chat {chatCode} on new message");
            }
        }

        public async Task SyncRoomChatOnMessageUpdateAsync(string chatCode, ChatMessageListModel message, CancellationToken cancellationToken = default)
        {
            try
            {
                // Cập nhật tin nhắn trong Redis
                await _redisChatService.UpdateMessageAsync(chatCode, message, cancellationToken);

                // Cập nhật thông tin tin nhắn cuối cùng trong room chat nếu cần
                var roomChat = await _redisRoomChatService.GetRoomChatAsync(chatCode, cancellationToken);
                if (roomChat?.LastMessageInfo?.Id == message.Id)
                {
                    await _redisRoomChatService.UpdateLastMessageAsync(chatCode, message, cancellationToken);
                }

                _logger.LogInformation($"Synced room chat {chatCode} on message update {message.Id}");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error syncing room chat {chatCode} on message update");
            }
        }

        public async Task SyncRoomChatOnMessageDeleteAsync(string chatCode, string messageId, CancellationToken cancellationToken = default)
        {
            try
            {
                // Xóa tin nhắn khỏi Redis
                await _redisChatService.DeleteMessageAsync(chatCode, messageId, cancellationToken);

                // Cập nhật thông tin tin nhắn cuối cùng trong room chat nếu cần
                var roomChat = await _redisRoomChatService.GetRoomChatAsync(chatCode, cancellationToken);
                if (roomChat?.LastMessageInfo?.Id.ToString() == messageId)
                {
                    // Lấy tin nhắn cuối cùng từ database
                    var lastMessage = await _chatMessageRepository.Get(
                        filter: cm => cm.ChatInfo.Code == chatCode && cm.DeleteDate == null,
                        orderBy: cm => cm.OrderByDescending(c => c.CreateDate)
                    ).FirstOrDefaultAsync(cancellationToken);

                    if (lastMessage != null)
                    {
                        var lastMessageModel = _mapper.Map<ChatMessageListModel>(lastMessage);
                        await _redisRoomChatService.UpdateLastMessageAsync(chatCode, lastMessageModel, cancellationToken);
                    }
                }

                _logger.LogInformation($"Synced room chat {chatCode} on message delete {messageId}");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error syncing room chat {chatCode} on message delete");
            }
        }

        public async Task SyncRoomChatOnMessageReadAsync(ulong userId, string chatCode, ulong messageId, CancellationToken cancellationToken = default)
        {
            try
            {
                // Reset số tin nhắn chưa đọc trong Redis
                await _redisRoomChatService.UpdateUnreadCountForUserWithNotificationAsync(chatCode, userId, 0, cancellationToken);

                _logger.LogInformation($"Synced room chat {chatCode} on message read by user {userId}");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error syncing room chat {chatCode} on message read");
            }
        }

        public async Task SyncAllRoomChatsFromDatabaseAsync(CancellationToken cancellationToken = default)
        {
            try
            {
                var chatInfos = await _chatInfoRepository.Get(
                    filter: ci => ci.DeleteDate == null,
                    includes: ci => ci.Include(c => c.LastMessage)
                                        .ThenInclude(lm => lm.User)
                                    .Include(c => c.LastMessage)
                                        .ThenInclude(lm => lm.ChatAttachments.Where(ca => ca.DeleteDate == null))
                                    .Include(c => c.ChatParticipants.Where(cp => cp.DeleteDate == null))
                                        .ThenInclude(cp => cp.User)
                ).ToListAsync(cancellationToken);

                foreach (var chatInfo in chatInfos)
                {
                    await SyncRoomChatFromDatabaseAsync(chatInfo.Code, cancellationToken);
                }

                _logger.LogInformation($"Synced all room chats from database");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error syncing all room chats from database");
            }
        }

        public async Task SyncRoomChatFromDatabaseAsync(string chatCode, CancellationToken cancellationToken = default)
        {
            try
            {
                var chatInfo = await _chatInfoRepository.Get(
                    filter: ci => ci.Code == chatCode && ci.DeleteDate == null,
                    includes: ci => ci.Include(c => c.LastMessage)
                                        .ThenInclude(lm => lm.User)
                                    .Include(c => c.LastMessage)
                                        .ThenInclude(lm => lm.ChatAttachments.Where(ca => ca.DeleteDate == null))
                                    .Include(c => c.ChatParticipants.Where(cp => cp.DeleteDate == null))
                                        .ThenInclude(cp => cp.User)
                ).FirstOrDefaultAsync(cancellationToken);

                if (chatInfo != null)
                {
                    var roomChatModel = _mapper.Map<ChatHistoryModel>(chatInfo);
                    
                    // Xử lý AvatarRoomChat và Title cho chat UserVsUser
                    if (chatInfo.Type == (int)AppEnums.ChatInfoType.UserVsUser)
                    {
                        // Tìm ChatParticipant của user đầu tiên (không phải bot)
                        var firstUserParticipant = chatInfo.ChatParticipants
                            .FirstOrDefault(cp => cp.UserId != null && cp.DeleteDate == null && cp.User != null);
                        
                        if (firstUserParticipant?.User != null)
                        {
                            // Nếu không có AvatarRoomChat, sử dụng avatar của user với đường dẫn đầy đủ
                            if (string.IsNullOrEmpty(roomChatModel.AvatarRoomChat))
                            {
                                roomChatModel.AvatarRoomChat = !string.IsNullOrEmpty(firstUserParticipant.User.Avatar)
                                    ? _urlHelper.BuildAvatarStorageUrl(_config.BaseUrl, firstUserParticipant.User.Avatar)
                                    : firstUserParticipant.User.Avatar;
                            }
                            
                            // Cập nhật title với tên của user
                            if (string.IsNullOrEmpty(roomChatModel.Title))
                            {
                                var fullName = $"{firstUserParticipant.User.Firstname} {firstUserParticipant.User.Lastname}".Trim();
                                roomChatModel.Title = !string.IsNullOrEmpty(fullName)
                                    ? fullName
                                    : firstUserParticipant.User.UserName;
                            }
                            
                            // Set Gender của user
                            roomChatModel.Gender = firstUserParticipant.User.Gender;
                        }
                    }
                    else
                    {
                        // Format AvatarRoomChat với đường dẫn đầy đủ cho các loại chat khác
                        if (!string.IsNullOrEmpty(roomChatModel.AvatarRoomChat) && !roomChatModel.AvatarRoomChat.StartsWith("http"))
                        {
                            roomChatModel.AvatarRoomChat = _urlHelper.BuildAvatarStorageUrl(_config.BaseUrl, roomChatModel.AvatarRoomChat);
                        }
                    }
                    
                    await _redisRoomChatService.SaveRoomChatAsync(chatCode, roomChatModel, cancellationToken);

                    // Đồng bộ cho tất cả participants
                    foreach (var participant in chatInfo.ChatParticipants)
                    {
                        await _redisRoomChatService.AddRoomChatToUserAsync(participant.UserId ?? 0, roomChatModel, cancellationToken);
                    }

                    _logger.LogInformation($"Synced room chat {chatCode} from database");
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error syncing room chat {chatCode} from database");
            }
        }

        public async Task SyncUserRoomChatsFromDatabaseAsync(ulong userId, CancellationToken cancellationToken = default)
        {
            try
            {
                // Lấy danh sách ChatParticipant của user với thông tin đầy đủ
                var userChatParticipants = await _chatParticipantRepository.Get(
                    filter: cp => cp.UserId == userId && cp.DeleteDate == null && cp.ChatInfo.DeleteDate == null,
                    includes: cp => cp.Include(c => c.ChatInfo)
                                        .ThenInclude(ci => ci.LastMessage)
                                            .ThenInclude(lm => lm.User)
                                    .Include(c => c.ChatInfo)
                                        .ThenInclude(ci => ci.LastMessage)
                                            .ThenInclude(lm => lm.ChatAttachments.Where(ca => ca.DeleteDate == null))
                                    .Include(c => c.ChatInfo)
                                        .ThenInclude(ci => ci.ChatParticipants.Where(cp => cp.DeleteDate == null))
                                            .ThenInclude(cp => cp.User)
                ).ToListAsync(cancellationToken);

                var roomChatModels = new List<ChatHistoryModel>();
                
                foreach (var participant in userChatParticipants)
                {
                    var ci = participant.ChatInfo;
                    var roomChatModel = _mapper.Map<ChatHistoryModel>(ci);
                    
                    // Set UnreadCount và IsQuiet từ ChatParticipant của user
                    roomChatModel.UnreadCount = participant.UnreadCount ?? 0;
                    roomChatModel.IsQuiet = participant.IsQuiet == 1;
                    
                    // Xử lý AvatarRoomChat và Title cho chat UserVsUser
                    if (ci.Type == (int)AppEnums.ChatInfoType.UserVsUser)
                    {
                        // Tìm ChatParticipant của user khác (không phải current user)
                        var otherParticipant = ci.ChatParticipants
                            .FirstOrDefault(cp => cp.UserId != userId && cp.DeleteDate == null && cp.User != null);
                        
                        if (otherParticipant?.User != null)
                        {
                            // Nếu không có AvatarRoomChat, sử dụng avatar của user khác với đường dẫn đầy đủ
                            if (string.IsNullOrEmpty(roomChatModel.AvatarRoomChat))
                            {
                                roomChatModel.AvatarRoomChat = !string.IsNullOrEmpty(otherParticipant.User.Avatar)
                                    ? _urlHelper.BuildAvatarStorageUrl(_config.BaseUrl, otherParticipant.User.Avatar)
                                    : otherParticipant.User.Avatar;
                            }
                            
                            // Cập nhật title với tên của user khác
                            if (string.IsNullOrEmpty(roomChatModel.Title))
                            {
                                var fullName = $"{otherParticipant.User.Firstname} {otherParticipant.User.Lastname}".Trim();
                                roomChatModel.Title = !string.IsNullOrEmpty(fullName)
                                    ? fullName
                                    : otherParticipant.User.UserName;
                            }
                            
                            // Set Gender của đối phương
                            roomChatModel.Gender = otherParticipant.User.Gender;
                        }
                    }
                    else
                    {
                        // Format AvatarRoomChat với đường dẫn đầy đủ cho các loại chat khác
                        if (!string.IsNullOrEmpty(roomChatModel.AvatarRoomChat) && !roomChatModel.AvatarRoomChat.StartsWith("http"))
                        {
                            roomChatModel.AvatarRoomChat = _urlHelper.BuildAvatarStorageUrl(_config.BaseUrl, roomChatModel.AvatarRoomChat);
                        }
                    }
                    
                    roomChatModels.Add(roomChatModel);
                }
                
                // Lưu danh sách room chats vào Redis
                await _redisRoomChatService.SaveUserRoomChatsAsync(userId, roomChatModels, cancellationToken);

                // Đồng bộ UnreadCount từ database vào Redis cho từng room chat
                var unreadCountSyncTasks = new List<Task<Dictionary<ulong, int>>>();
                foreach (var participant in userChatParticipants)
                {
                    if (participant.UserId.HasValue)
                    {
                        // Lấy unread count từ database
                        var dbUnreadCount = participant.UnreadCount ?? 0;
                        
                        // Cập nhật vào Redis
                        var syncTask = _redisRoomChatService.UpdateUnreadCountForUserWithNotificationAsync(
                            participant.ChatInfo.Code, 
                            participant.UserId.Value, 
                            (int)dbUnreadCount, 
                            cancellationToken);
                        
                        unreadCountSyncTasks.Add(syncTask);
                    }
                }

                // Đợi tất cả task đồng bộ unread count hoàn thành
                if (unreadCountSyncTasks.Count > 0)
                {
                    await Task.WhenAll(unreadCountSyncTasks);
                    _logger.LogInformation($"Synced unread count for {unreadCountSyncTasks.Count} room chats for user {userId}");
                }

                _logger.LogInformation($"Synced {roomChatModels.Count} room chats and unread counts for user {userId} from database");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error syncing room chats for user {userId} from database");
            }
        }

        public async Task ClearRoomChatCacheAsync(string chatCode, CancellationToken cancellationToken = default)
        {
            try
            {
                await _redisRoomChatService.DeleteRoomChatAsync(chatCode, cancellationToken);
                await _redisChatService.ClearChatMessagesAsync(chatCode, cancellationToken);

                _logger.LogInformation($"Cleared room chat cache for {chatCode}");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error clearing room chat cache for {chatCode}");
            }
        }

        public async Task ClearUserRoomChatCacheAsync(ulong userId, string chatCode, CancellationToken cancellationToken = default)
        {
            try
            {
                await _redisRoomChatService.RemoveRoomChatFromUserAsync(userId, chatCode, cancellationToken);
                await _redisRoomChatService.UpdateUnreadCountForUserWithNotificationAsync(chatCode, userId, 0, cancellationToken);

                _logger.LogInformation($"Cleared user room chat cache for user {userId} and room {chatCode}");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error clearing user room chat cache for user {userId} and room {chatCode}");
            }
        }

        #region ChatMessage Sync Methods

        /// <summary>
        /// Đồng bộ tất cả tin nhắn chat từ database vào Redis
        /// </summary>
        public async Task SyncAllChatMessagesFromDatabaseAsync(CancellationToken cancellationToken = default)
        {
            try
            {
                var chatInfos = await _chatInfoRepository.Get(
                    filter: ci => ci.DeleteDate == null
                ).ToListAsync(cancellationToken);

                foreach (var chatInfo in chatInfos)
                {
                    await SyncChatMessagesByRoomFromDatabaseAsync(chatInfo.Code, 50, cancellationToken);
                }

                _logger.LogInformation("Synced all chat messages from database to Redis");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error syncing all chat messages from database");
            }
        }

        /// <summary>
        /// Đồng bộ tin nhắn của một room chat cụ thể từ database vào Redis
        /// </summary>
        public async Task SyncChatMessagesByRoomFromDatabaseAsync(string chatCode, int pageSize = 50, CancellationToken cancellationToken = default)
        {
            try
            {
                // Lấy thông tin chat
                var chatInfo = await _chatInfoRepository.Get(
                    filter: ci => ci.Code == chatCode && ci.DeleteDate == null
                ).FirstOrDefaultAsync(cancellationToken);

                if (chatInfo == null)
                {
                    _logger.LogWarning($"Chat room {chatCode} not found");
                    return;
                }

                // Lấy tin nhắn từ database (lấy theo batch để tránh quá tải)
                ulong pageNumber = 0;
                int totalMessages = 0;

                while (true)
                {
                    var messages = await _chatMessageRepository.Get(
                        filter: cm => cm.ChatInfo.Code == chatCode && cm.DeleteDate == null,
                        orderBy: cm => cm.OrderBy(c => c.CreateDate),
                        pageNumber: pageNumber,
                        pageSize: (ulong)pageSize,
                        includes: cm => cm.Include(c => c.User)
                                        .Include(c => c.ChatInfo)
                                        .Include(c => c.BotInfo)
                                        .Include(c => c.ChatAttachments.Where(ca => ca.DeleteDate == null))
                                        .Include(c => c.ChatMessageReactions.Where(r => r.DeleteDate == null))
                                            .ThenInclude(r => r.ReactionType)
                                        .Include(c => c.ChatMessageReactions.Where(r => r.DeleteDate == null))
                                            .ThenInclude(r => r.User)
                                        .Include(c => c.ReplyToMessage)
                                            .ThenInclude(rtm => rtm.User)
                                        .Include(c => c.ReplyToMessage)
                                            .ThenInclude(rtm => rtm.ChatAttachments.Where(ca => ca.DeleteDate == null))
                    ).ToListAsync(cancellationToken);

                    if (!messages.Any())
                        break;

                    var messageModels = _mapper.Map<List<ChatMessageListModel>>(messages);
                    
                    // Format FileUrl cho ChatAttachments
                    foreach (var messageModel in messageModels)
                    {
                        if (messageModel.ChatAttachments != null && messageModel.ChatAttachments.Any())
                        {
                            foreach (var attachment in messageModel.ChatAttachments)
                            {
                                if (!string.IsNullOrEmpty(attachment.FileName))
                                {
                                    attachment.FileUrl = _urlHelper.BuildFileChatStorageUrl(_config.BaseUrl, attachment.FileName);
                                }
                            }
                        }
                    }
                    
                    totalMessages += messageModels.Count;

                    // Lưu từng tin nhắn vào Redis
                    foreach (var messageModel in messageModels)
                    {
                        await _redisChatService.SaveMessageAsync(chatCode, messageModel, cancellationToken);
                    }

                    pageNumber++;
                }

                _logger.LogInformation($"Synced {totalMessages} messages for room {chatCode} from database");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error syncing messages for room {chatCode} from database");
            }
        }

        /// <summary>
        /// Đồng bộ tin nhắn cụ thể từ database vào Redis
        /// </summary>
        public async Task SyncChatMessageFromDatabaseAsync(string chatCode, ulong messageId, CancellationToken cancellationToken = default)
        {
            try
            {
                var message = await _chatMessageRepository.Get(
                    filter: cm => cm.Id == messageId && cm.ChatInfo.Code == chatCode && cm.DeleteDate == null,
                    includes: cm => cm.Include(c => c.User)
                                    .Include(c => c.ChatInfo)
                                    .Include(c => c.BotInfo)
                                    .Include(c => c.ChatAttachments.Where(ca => ca.DeleteDate == null))
                                    .Include(c => c.ChatMessageReactions.Where(r => r.DeleteDate == null))
                                        .ThenInclude(r => r.ReactionType)
                                    .Include(c => c.ChatMessageReactions.Where(r => r.DeleteDate == null))
                                        .ThenInclude(r => r.User)
                                    .Include(c => c.ReplyToMessage)
                                        .ThenInclude(rtm => rtm.User)
                ).FirstOrDefaultAsync(cancellationToken);

                if (message != null)
                {
                    var messageModel = _mapper.Map<ChatMessageListModel>(message);
                    
                    // Format FileUrl cho ChatAttachments
                    if (messageModel.ChatAttachments != null && messageModel.ChatAttachments.Any())
                    {
                        foreach (var attachment in messageModel.ChatAttachments)
                        {
                            if (!string.IsNullOrEmpty(attachment.FileName))
                            {
                                attachment.FileUrl = _urlHelper.BuildFileChatStorageUrl(_config.BaseUrl, attachment.FileName);
                            }
                        }
                    }
                    
                    await _redisChatService.SaveMessageAsync(chatCode, messageModel, cancellationToken);

                    _logger.LogInformation($"Synced message {messageId} for room {chatCode} from database");
                }
                else
                {
                    _logger.LogWarning($"Message {messageId} not found in room {chatCode}");
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error syncing message {messageId} for room {chatCode} from database");
            }
        }

        /// <summary>
        /// Đồng bộ tin nhắn của user từ database (tất cả các room mà user tham gia)
        /// </summary>
        public async Task SyncUserChatMessagesFromDatabaseAsync(ulong userId, int pageSize = 50, CancellationToken cancellationToken = default)
        {
            try
            {
                // Lấy danh sách các room chat mà user tham gia
                var userChatCodes = await _chatParticipantRepository.Get(
                    filter: cp => cp.UserId == userId && cp.DeleteDate == null && cp.ChatInfo.DeleteDate == null,
                    includes: cp => cp.Include(c => c.ChatInfo)
                ).Select(cp => cp.ChatInfo.Code).ToListAsync(cancellationToken);

                foreach (var chatCode in userChatCodes)
                {
                    await SyncChatMessagesByRoomFromDatabaseAsync(chatCode, pageSize, cancellationToken);
                }

                _logger.LogInformation($"Synced chat messages for user {userId} from {userChatCodes.Count} rooms");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error syncing chat messages for user {userId} from database");
            }
        }

        /// <summary>
        /// Xóa cache tin nhắn của một room chat cụ thể
        /// </summary>
        public async Task ClearChatMessagesCacheAsync(string chatCode, CancellationToken cancellationToken = default)
        {
            try
            {
                await _redisChatService.ClearChatMessagesAsync(chatCode, cancellationToken);
                _logger.LogInformation($"Cleared chat messages cache for room {chatCode}");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error clearing chat messages cache for room {chatCode}");
            }
        }

        /// <summary>
        /// Làm mới cache tin nhắn của một room chat (xóa và sync lại từ database)
        /// </summary>
        public async Task RefreshChatMessagesCacheAsync(string chatCode, int pageSize = 50, CancellationToken cancellationToken = default)
        {
            try
            {
                // Xóa cache hiện tại
                await ClearChatMessagesCacheAsync(chatCode, cancellationToken);

                // Sync lại từ database
                await SyncChatMessagesByRoomFromDatabaseAsync(chatCode, pageSize, cancellationToken);

                _logger.LogInformation($"Refreshed chat messages cache for room {chatCode}");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error refreshing chat messages cache for room {chatCode}");
            }
        }

        /// <summary>
        /// Đồng bộ tin nhắn mới nhất của room từ database (lấy N tin nhắn cuối)
        /// </summary>
        public async Task SyncLatestChatMessagesFromDatabaseAsync(string chatCode, int takeCount = 20, CancellationToken cancellationToken = default)
        {
            try
            {
                var messages = await _chatMessageRepository.Get(
                    filter: cm => cm.ChatInfo.Code == chatCode && cm.DeleteDate == null,
                    orderBy: cm => cm.OrderByDescending(c => c.CreateDate),
                    pageNumber: 0,
                    pageSize: (ulong)takeCount,
                    includes: cm => cm.Include(c => c.User)
                                    .Include(c => c.ChatInfo)
                                    .Include(c => c.BotInfo)
                                    .Include(c => c.ChatAttachments.Where(ca => ca.DeleteDate == null))
                                    .Include(c => c.ChatMessageReactions.Where(r => r.DeleteDate == null))
                                        .ThenInclude(r => r.ReactionType)
                                    .Include(c => c.ChatMessageReactions.Where(r => r.DeleteDate == null))
                                        .ThenInclude(r => r.User)
                                    .Include(c => c.ReplyToMessage)
                                        .ThenInclude(rtm => rtm.User)
                ).ToListAsync(cancellationToken);

                if (messages.Any())
                {
                    var messageModels = _mapper.Map<List<ChatMessageListModel>>(messages);
                    
                    // Format FileUrl cho ChatAttachments
                    foreach (var messageModel in messageModels)
                    {
                        if (messageModel.ChatAttachments != null && messageModel.ChatAttachments.Any())
                        {
                            foreach (var attachment in messageModel.ChatAttachments)
                            {
                                if (!string.IsNullOrEmpty(attachment.FileName))
                                {
                                    attachment.FileUrl = _urlHelper.BuildFileChatStorageUrl(_config.BaseUrl, attachment.FileName);
                                }
                            }
                        }
                    }
                    
                    // Reverse để có thứ tự từ cũ đến mới
                    messageModels.Reverse();
                    
                    // Lưu từng tin nhắn vào Redis
                    foreach (var messageModel in messageModels)
                    {
                        await _redisChatService.SaveMessageAsync(chatCode, messageModel, cancellationToken);
                    }

                    _logger.LogInformation($"Synced {messages.Count} latest messages for room {chatCode} from database");
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error syncing latest messages for room {chatCode} from database");
            }
        }

        /// <summary>
        /// Kiểm tra và đồng bộ tin nhắn bị thiếu trong Redis so với database
        /// </summary>
        public async Task SyncMissingChatMessagesAsync(string chatCode, CancellationToken cancellationToken = default)
        {
            try
            {
                // Lấy tin nhắn cuối cùng trong Redis
                var redisMessages = await _redisChatService.GetMessagesAsync(chatCode, 0, 1, null, cancellationToken);
                var lastRedisMessage = redisMessages.OrderByDescending(m => m.Id).FirstOrDefault();
                ulong? lastRedisMessageId = lastRedisMessage?.Id;

                // Lấy tin nhắn từ database sau ID cuối cùng trong Redis
                var newMessages = await _chatMessageRepository.Get(
                    filter: cm => cm.ChatInfo.Code == chatCode && cm.DeleteDate == null && 
                                 (lastRedisMessageId == null || cm.Id > lastRedisMessageId),
                    orderBy: cm => cm.OrderBy(c => c.CreateDate),
                    includes: cm => cm.Include(c => c.User)
                                    .Include(c => c.ChatInfo)
                                    .Include(c => c.BotInfo)
                                    .Include(c => c.ChatAttachments.Where(ca => ca.DeleteDate == null))
                                    .Include(c => c.ChatMessageReactions.Where(r => r.DeleteDate == null))
                                        .ThenInclude(r => r.ReactionType)
                                    .Include(c => c.ChatMessageReactions.Where(r => r.DeleteDate == null))
                                        .ThenInclude(r => r.User)
                                    .Include(c => c.ReplyToMessage)
                                        .ThenInclude(rtm => rtm.User)
                ).ToListAsync(cancellationToken);

                if (newMessages.Any())
                {
                    var messageModels = _mapper.Map<List<ChatMessageListModel>>(newMessages);
                    
                    // Format FileUrl cho ChatAttachments
                    foreach (var messageModel in messageModels)
                    {
                        if (messageModel.ChatAttachments != null && messageModel.ChatAttachments.Any())
                        {
                            foreach (var attachment in messageModel.ChatAttachments)
                            {
                                if (!string.IsNullOrEmpty(attachment.FileName))
                                {
                                    attachment.FileUrl = _urlHelper.BuildFileChatStorageUrl(_config.BaseUrl, attachment.FileName);
                                }
                            }
                        }
                    }
                    
                    // Lưu từng tin nhắn vào Redis
                    foreach (var messageModel in messageModels)
                    {
                        await _redisChatService.SaveMessageAsync(chatCode, messageModel, cancellationToken);
                    }

                    _logger.LogInformation($"Synced {newMessages.Count} missing messages for room {chatCode}");
                }
                else
                {
                    _logger.LogInformation($"No missing messages found for room {chatCode}");
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error syncing missing messages for room {chatCode}");
            }
        }

        #endregion
    }
}