using AutoMapper;
using CoreV2.Application.Extensions;
using CoreV2.Application.Repositories;
using CoreV2.Application.Services;
using CoreV2.Domain.Models.Chat;
using CoreV2.Domain.Models.Common;
using MediatR;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using CoreV2.Application.Helpers;
using Microsoft.Extensions.Options;
using CoreV2.Domain.Constants;
using Microsoft.Extensions.Logging;
using System.Linq;

namespace CoreV2.Application.Features.ChatUser.Queries
{
    public class GetChatUserMessagesByChatCodeQuery : BasePaginationQuery, IRequest<Paged<List<ChatMessageListModel>>?>
    {
        [FromQuery(Name = "chatCode")]
        public string? ChatCode { get; set; }

        [FromQuery(Name = "keyword")]
        public string? Keyword { get; set; }

        public class GetChatUserMessagesByChatCodeQueryHandler : IRequestHandler<GetChatUserMessagesByChatCodeQuery, Paged<List<ChatMessageListModel>>?>
        {
            private readonly IChatMessageRepository _chatMessageRepository;
            private readonly IChatParticipantRepository _chatParticipantRepository;
            private readonly IChatInfoRepository _chatInfoRepository;
            private readonly IRedisChatService _redisChatService;
            private readonly IRedisRoomChatService _redisRoomChatService;
            private readonly IChatSyncService _chatSyncService;
            private readonly IMapper _mapper;
            private readonly Config _config;
            private readonly ILogger<GetChatUserMessagesByChatCodeQueryHandler> _logger;
            private readonly UrlHelper _urlHelper;

            public GetChatUserMessagesByChatCodeQueryHandler(
                IChatMessageRepository chatMessageRepository,
                IChatParticipantRepository chatParticipantRepository,
                IChatInfoRepository chatInfoRepository,
                IRedisChatService redisChatService,
                IRedisRoomChatService redisRoomChatService,
                IChatSyncService chatSyncService,
                IMapper mapper,
                IOptions<Config> config,
                ILogger<GetChatUserMessagesByChatCodeQueryHandler> logger,
                UrlHelper urlHelper)
            {
                _chatMessageRepository = chatMessageRepository;
                _chatParticipantRepository = chatParticipantRepository;
                _chatInfoRepository = chatInfoRepository;
                _redisChatService = redisChatService;
                _redisRoomChatService = redisRoomChatService;
                _chatSyncService = chatSyncService;
                _mapper = mapper;
                _config = config.Value;
                _logger = logger;
                _urlHelper = urlHelper;
            }

            public async Task<Paged<List<ChatMessageListModel>>?> Handle(GetChatUserMessagesByChatCodeQuery query, CancellationToken cancellationToken)
            {
                // Validation: Cần có ít nhất ChatInfoId hoặc ChatCode
                if (string.IsNullOrEmpty(query.ChatCode))
                {
                    throw new ArgumentException("ChatCode is required");
                }

                Domain.Entities.ChatInfo? chatInfo = null;

                // Tìm ChatInfo theo Id hoặc Code
                if (!string.IsNullOrEmpty(query.ChatCode))
                {
                    chatInfo = await _chatInfoRepository.Get(
                        filter: ci => ci.Code == query.ChatCode && ci.DeleteDate == null)
                        .FirstOrDefaultAsync(cancellationToken);
                }

                if (chatInfo == null)
                {
                    return null;
                }

                // Kiểm tra quyền của User thông qua ChatParticipant và lấy thông tin tất cả participants
                var chatParticipants = await _chatParticipantRepository.Get(
                    filter: cp => cp.ChatInfoId == chatInfo.Id && cp.DeleteDate == null)
                    .Include(cp => cp.User)
                    .ToListAsync(cancellationToken);

                var hasPermission = chatParticipants.Any(cp => cp.UserId == query.UserId);
                if (!hasPermission)
                {
                    return null;
                }

                // Thử lấy tin nhắn từ Redis trước
                var redisMessages = await _redisChatService.GetMessagesAsync(
                    query.ChatCode, 
                    skip: (int)(query.PageNumber * query.PageSize), 
                    take: (int)query.PageSize, 
                    keyword: query.Keyword,
                    cancellationToken);

                if (redisMessages.Any())
                {
                    _logger.LogInformation($"Retrieved {redisMessages.Count} messages from Redis for chat {query.ChatCode}");

                    // Xử lý đường dẫn đầy đủ cho avatar và attachments
                    ProcessMessageUrls(redisMessages);

                    // Thêm thông tin UserHasRead cho từng message
                    await AddUserHasReadInfoAsync(redisMessages, query.ChatCode, chatParticipants, cancellationToken);

                    // Tính tổng số tin nhắn để phân trang
                    var totalCount = await _redisChatService.GetMessageCountAsync(query.ChatCode, query.Keyword, cancellationToken);
                    
                    return new Paged<List<ChatMessageListModel>>(
                        redisMessages, 
                        query.PageNumber, 
                        query.PageSize, 
                        (ulong)totalCount);
                }

                // Nếu không có dữ liệu trong Redis, thử sync từ database trước
                try
                {
                    await _chatSyncService.SyncChatMessagesByRoomFromDatabaseAsync(query.ChatCode, (int)query.PageSize, cancellationToken);
                    _logger.LogInformation($"Synced chat messages {query.ChatCode} from database to Redis");
                    
                    // Thử lấy lại từ Redis sau khi sync
                    redisMessages = await _redisChatService.GetMessagesAsync(
                        query.ChatCode, 
                        skip: (int)(query.PageNumber * query.PageSize), 
                        take: (int)query.PageSize, 
                        keyword: query.Keyword,
                        cancellationToken);
                    
                    if (redisMessages.Any())
                    {
                        _logger.LogInformation($"Retrieved {redisMessages.Count} messages from Redis after sync for chat {query.ChatCode}");

                        // Xử lý đường dẫn đầy đủ cho avatar và attachments
                        ProcessMessageUrls(redisMessages);

                        // Thêm thông tin UserHasRead cho từng message
                        await AddUserHasReadInfoAsync(redisMessages, query.ChatCode, chatParticipants, cancellationToken);

                        // Tính tổng số tin nhắn để phân trang
                        var totalCount = await _redisChatService.GetMessageCountAsync(query.ChatCode, query.Keyword, cancellationToken);
                        
                        return new Paged<List<ChatMessageListModel>>(
                            redisMessages, 
                            query.PageNumber, 
                            query.PageSize, 
                            (ulong)totalCount);
                    }
                }
                catch (Exception syncEx)
                {
                    _logger.LogWarning(syncEx, $"Failed to sync chat {query.ChatCode} from database, falling back to database query");
                }

                // Nếu vẫn không có dữ liệu trong Redis, lấy từ database
                // Chuẩn bị keyword không dấu để tìm kiếm
                var normalizedKeyword = !string.IsNullOrEmpty(query.Keyword) ? query.Keyword.RemoveDiacritics() : null;
                
                var paged = await _chatMessageRepository.GetPagination(
                    filter: cm => cm.ChatInfoId == chatInfo.Id && cm.DeleteDate == null
                                 && (string.IsNullOrEmpty(query.Keyword) || 
                                     (!string.IsNullOrEmpty(cm.MessageText) && 
                                      (cm.MessageText.Contains(query.Keyword) || 
                                       (!string.IsNullOrEmpty(normalizedKeyword) && cm.MessageText.Contains(normalizedKeyword))))),
                    orderBy: cm => cm.OrderByDescending(c => c.CreateDate).ThenByDescending(c => c.Id),
                    includes: query => query.Include(cm => cm.User)
                                           .Include(cm => cm.ChatAttachments.Where(ca => ca.DeleteDate == null))
                                           .Include(cm => cm.ChatInfo)
                                           .Include(cm => cm.ChatMessageReactions)
                                               .ThenInclude(r => r.ReactionType)
                                           .Include(cm => cm.ChatMessageReactions)
                                               .ThenInclude(r => r.User)
                                           .Include(cm => cm.ReplyToMessage)
                                               .ThenInclude(rtm => rtm.User)
                                           .Include(cm => cm.ReplyToMessage)
                                               .ThenInclude(rtm => rtm.ChatAttachments.Where(ca => ca.DeleteDate == null)),
                    pageNumber: query.PageNumber,
                    pageSize: query.PageSize,
                    cancellationToken: cancellationToken);

                var chatMessages = paged.ProjectToList<Domain.Entities.ChatMessage, ChatMessageListModel>(_mapper.ConfigurationProvider);

                                    // Xử lý đường dẫn đầy đủ cho avatar và attachments
                    if (chatMessages?.Data != null && chatMessages.Data.Count > 0)
                    {
                        ProcessMessageUrls(chatMessages.Data);

                        // Thêm thông tin UserHasRead cho từng message
                        await AddUserHasReadInfoAsync(chatMessages.Data, query.ChatCode, chatParticipants, cancellationToken);

                        // Cache tin nhắn vào Redis để lần sau sử dụng
                        try
                        {
                            foreach (var message in chatMessages.Data)
                            {
                                await _redisChatService.SaveMessageAsync(query.ChatCode, message, cancellationToken);
                            }
                            _logger.LogInformation($"Cached {chatMessages.Data.Count} messages to Redis for chat {query.ChatCode}");
                        }
                        catch (Exception cacheEx)
                        {
                            _logger.LogWarning(cacheEx, $"Failed to cache messages to Redis for chat {query.ChatCode}");
                        }
                    }

                return chatMessages;
            }

            private void ProcessMessageUrls(List<ChatMessageListModel> messages, bool isGetDataDB = false)
            {
                foreach (var message in messages)
                {
                    // Xử lý UserAvatar
                    if (!string.IsNullOrEmpty(message.UserAvatar))
                    {
                        message.UserAvatar = _urlHelper.BuildAvatarStorageUrl(_config.BaseUrl, message.UserAvatar);
                    }

                    if (message.ChatAttachments?.Count > 0)
                    {
                        foreach (var attachment in message.ChatAttachments)
                        {
                            if (!string.IsNullOrEmpty(attachment.FileUrl))
                            {
                                attachment.FileUrl = _urlHelper.BuildFileChatStorageUrl(_config.BaseUrl, attachment.FileUrl);
                            }
                        }
                    }

                    // Xử lý ReplyToMessage nếu có
                    if (message.ReplyToMessage != null)
                    {
                        // Xử lý UserAvatar của ReplyToMessage
                        if (!string.IsNullOrEmpty(message.ReplyToMessage.UserAvatar))
                        {
                            message.ReplyToMessage.UserAvatar = _urlHelper.BuildAvatarStorageUrl(_config.BaseUrl, message.ReplyToMessage.UserAvatar);
                        }

                        // Xử lý ChatAttachments của ReplyToMessage
                        if (message.ReplyToMessage.ChatAttachments?.Count > 0)
                        {
                            foreach (var attachment in message.ReplyToMessage.ChatAttachments)
                            {
                                if (!string.IsNullOrEmpty(attachment.FileUrl))
                                {
                                    attachment.FileUrl = _urlHelper.BuildFileChatStorageUrl(_config.BaseUrl, attachment.FileUrl);
                                }
                            }
                        }
                    }
                }
            }

            /// <summary>
            /// Thêm thông tin UserHasRead cho danh sách messages
            /// </summary>
            private async Task AddUserHasReadInfoAsync(List<ChatMessageListModel> messages, string chatCode, List<Domain.Entities.ChatParticipant> participants, CancellationToken cancellationToken)
            {
                try
                {
                    // Lấy tất cả last read messages từ Redis
                    var allLastReadMessages = await _redisRoomChatService.GetAllLastReadMessagesAsync(chatCode, cancellationToken);
                    
                    if (!allLastReadMessages.Any())
                    {
                        _logger.LogInformation($"No last read messages found for chat {chatCode}");
                        return;
                    }

                    // Sử dụng lại ChatParticipant đã query ở trên để lấy thông tin user
                    var userInfoDict = participants
                        .Where(cp => cp.User != null)
                        .ToDictionary(cp => cp.UserId, cp => new
                        {
                            UserName = $"{cp.User.Firstname} {cp.User.Lastname}".Trim(),
                            UserAvatar = !string.IsNullOrEmpty(cp.User.Avatar) 
                                ? _urlHelper.BuildAvatarStorageUrl(_config.BaseUrl, cp.User.Avatar)
                                : null
                        });

                    // Xử lý từng message
                    foreach (var message in messages)
                    {
                        var userHasReadList = new List<UserHasReadModel>();

                        foreach (var lastReadEntry in allLastReadMessages)
                        {
                            var userId = lastReadEntry.Key;
                            var lastReadMessageId = lastReadEntry.Value;

                            // Nếu user đã đọc đến message này hoặc sau message này
                            if (lastReadMessageId == message.Id)
                            {
                                var userInfo = userInfoDict.GetValueOrDefault(userId);
                                userHasReadList.Add(new UserHasReadModel
                                {
                                    UserId = userId,
                                    UserName = userInfo?.UserName,
                                    UserAvatar = userInfo?.UserAvatar,
                                    ReadTime = DateTime.UtcNow // Có thể cần lưu thời gian đọc thực tế
                                });
                            }
                        }

                        message.UserHasRead = userHasReadList;
                    }

                    _logger.LogInformation($"Added UserHasRead info for {messages.Count} messages in chat {chatCode}");
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, $"Error adding UserHasRead info for chat {chatCode}");
                }
            }
        }
    }
} 