using AutoMapper;
using CoreV2.Application.Extensions;
using CoreV2.Application.Repositories;
using CoreV2.Application.Services;
using CoreV2.Domain.Models.Chat;
using CoreV2.Domain.Models.Common;
using MediatR;
using Microsoft.EntityFrameworkCore;
using CoreV2.Application.Helpers;
using CoreV2.Domain.Constants;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace CoreV2.Application.Features.ChatUser.Queries
{
    public class GetPaginationUserChatInfoQuery : BasePaginationQuery, IRequest<Paged<List<ChatHistoryModel>>>
    {
        public string? Keyword { get; set; }

        public class GetPaginationUserChatInfoQueryHandler : IRequestHandler<GetPaginationUserChatInfoQuery, Paged<List<ChatHistoryModel>>>
        {
            private readonly IChatInfoRepository _chatInfoRepository;
            private readonly IChatParticipantRepository _chatParticipantRepository;
            private readonly IChatMessageRepository _chatMessageRepository;
            private readonly IFriendshipRepository _friendshipRepository;
            private readonly IFriendRequestRepository _friendRequestRepository;
            private readonly IRedisRoomChatService _redisRoomChatService;
            private readonly IRedisChatService _redisChatService;
            private readonly IChatSyncService _chatSyncService;
            private readonly IMapper _mapper;
            private readonly ILogger<GetPaginationUserChatInfoQueryHandler> _logger;
            private readonly Config _config;
            private readonly UrlHelper _urlHelper;

            public GetPaginationUserChatInfoQueryHandler(
                IChatInfoRepository chatInfoRepository,
                IChatParticipantRepository chatParticipantRepository,
                IChatMessageRepository chatMessageRepository,
                IFriendshipRepository friendshipRepository,
                IFriendRequestRepository friendRequestRepository,
                IRedisRoomChatService redisRoomChatService,
                IRedisChatService redisChatService,
                IChatSyncService chatSyncService,
                IMapper mapper,
                ILogger<GetPaginationUserChatInfoQueryHandler> logger,
                IOptions<Config> config,
                UrlHelper urlHelper)
            {
                _chatInfoRepository = chatInfoRepository;
                _chatParticipantRepository = chatParticipantRepository;
                _chatMessageRepository = chatMessageRepository;
                _friendshipRepository = friendshipRepository;
                _friendRequestRepository = friendRequestRepository;
                _redisRoomChatService = redisRoomChatService;
                _redisChatService = redisChatService;
                _chatSyncService = chatSyncService;
                _mapper = mapper;
                _logger = logger;
                _config = config.Value;
                _urlHelper = urlHelper;
            }

            public async Task<Paged<List<ChatHistoryModel>>> Handle(GetPaginationUserChatInfoQuery query, CancellationToken cancellationToken)
            {
                // Thử lấy từ Redis trước
                var redisRoomChats = await _redisRoomChatService.GetUserRoomChatsAsync(query.UserId, cancellationToken);
                
                if (redisRoomChats.Any())
                {
                    // Lọc theo keyword nếu có và chỉ lấy UserVsUser hoặc Group
                    var filteredRoomChats = redisRoomChats.Where(r => 
                        r.Type == (int)AppEnums.ChatInfoType.UserVsUser || 
                        r.Type == (int)AppEnums.ChatInfoType.Group).ToList();
                    
                    if (!string.IsNullOrEmpty(query.Keyword))
                    {
                        filteredRoomChats = filteredRoomChats.Where(r => 
                            r.Title.ContainsIgnoreDiacritics(query.Keyword)).ToList();
                    }

                    // Kiểm tra và bỏ qua các UserVsUser room chưa có tin nhắn và chưa là bạn bè
                    var validRoomChats = new List<ChatHistoryModel>();
                    foreach (var roomChat in filteredRoomChats)
                    {
                        // if (roomChat.Type == (int)AppEnums.ChatInfoType.UserVsUser)
                        // {
                        //     // Kiểm tra số tin nhắn trong Redis trước
                        //     var messageCount = await _redisChatService.GetMessageCountAsync(roomChat.Code, cancellationToken: cancellationToken);
                            
                        //     // Nếu không có tin nhắn trong Redis, kiểm tra database
                        //     if (messageCount == 0)
                        //     {
                        //         var dbMessageCount = await _chatMessageRepository.Get(
                        //             filter: cm => cm.ChatInfo.Code == roomChat.Code && cm.DeleteDate == null
                        //         ).CountAsync(cancellationToken);
                                
                        //         if (dbMessageCount == 0)
                        //         {
                        //             // Nếu chưa có tin nhắn, kiểm tra xem có phải bạn bè không
                        //             var otherUserId = await GetOtherUserIdInRoomAsync(roomChat.Code, query.UserId, cancellationToken);
                        //             if (otherUserId.HasValue)
                        //             {
                        //                 var areFriends = await AreFriendsAsync(query.UserId, otherUserId.Value, cancellationToken);
                        //                 if (!areFriends)
                        //                 {
                        //                     // Bỏ qua room này vì chưa có tin nhắn và chưa là bạn bè
                        //                     _logger.LogInformation($"Skipping UserVsUser room {roomChat.Code} - no messages and not friends");
                        //                     continue;
                        //                 }
                        //             }
                        //             else
                        //             {
                        //                 // Không tìm thấy user khác, bỏ qua room
                        //                 _logger.LogInformation($"Skipping UserVsUser room {roomChat.Code} - other user not found");
                        //                 continue;
                        //             }
                        //         }
                        //     }
                        // }
                        
                        validRoomChats.Add(roomChat);
                    }

                    // Sắp xếp theo thời gian cập nhật (mới nhất trước)
                    var sortedRoomChats = validRoomChats
                        .OrderByDescending(r => r.UpdateDate)
                        .ThenByDescending(r => r.CreateDate)
                        .ToList();

                    // Phân trang
                    var totalCount = sortedRoomChats.Count;
                    var skip = (int)((query.PageNumber) * query.PageSize);
                    var pagedRoomChats = sortedRoomChats
                        .Skip(skip)
                        .Take((int)query.PageSize)
                        .ToList();

                    // Cập nhật số tin nhắn chưa đọc từ Redis và đảm bảo AvatarRoomChat được map
                    foreach (var roomChat in pagedRoomChats)
                    {
                        var unreadCount = await _redisRoomChatService.GetUnreadCountForUserAsync(roomChat.Code, query.UserId, cancellationToken);
                        roomChat.UnreadCount = unreadCount;
                        
                        // Format AvatarRoomChat với đường dẫn đầy đủ nếu chưa có
                        if (!string.IsNullOrEmpty(roomChat.AvatarRoomChat) && !roomChat.AvatarRoomChat.StartsWith("http"))
                        {
                            roomChat.AvatarRoomChat = _urlHelper.BuildAvatarStorageUrl(_config.BaseUrl, roomChat.AvatarRoomChat);
                        }

                        // Thêm thông tin friendship cho UserVsUser chat
                        if (roomChat.Type == (int)AppEnums.ChatInfoType.UserVsUser)
                        {
                            var otherUserId = await GetOtherUserIdInRoomAsync(roomChat.Code, query.UserId, cancellationToken);
                            if (otherUserId.HasValue)
                            {
                                var (isFriend, friendRequest) = await GetFriendshipInfoAsync(query.UserId, otherUserId.Value, cancellationToken);
                                roomChat.IsFriend = isFriend;
                                roomChat.FriendRequest = friendRequest;
                            }
                        }
                    }

                    return new Paged<List<ChatHistoryModel>>(
                        pagedRoomChats, 
                        query.PageNumber, 
                        query.PageSize, 
                        (ulong)totalCount);
                }

                // Nếu không có dữ liệu trong Redis, thử sync từ database trước
                try
                {
                    await _chatSyncService.SyncUserRoomChatsFromDatabaseAsync(query.UserId, cancellationToken);
                    _logger.LogInformation($"Synced user {query.UserId} room chats from database");
                    
                    // Thử lấy lại từ Redis sau khi sync
                    redisRoomChats = await _redisRoomChatService.GetUserRoomChatsAsync(query.UserId, cancellationToken);
                    if (redisRoomChats.Any())
                    {
                        // Xử lý lại với dữ liệu đã sync - chỉ lấy UserVsUser hoặc Group
                        var filteredRoomChats = redisRoomChats.Where(r => 
                            r.Type == (int)AppEnums.ChatInfoType.UserVsUser || 
                            r.Type == (int)AppEnums.ChatInfoType.Group).ToList();
                        
                        if (!string.IsNullOrEmpty(query.Keyword))
                        {
                            filteredRoomChats = filteredRoomChats.Where(r => 
                                r.Title.ContainsIgnoreDiacritics(query.Keyword)
                            ).ToList();
                        }

                        // Kiểm tra và bỏ qua các UserVsUser room chưa có tin nhắn và chưa là bạn bè
                        var validRoomChats = new List<ChatHistoryModel>();
                        foreach (var roomChat in filteredRoomChats)
                        {
                            // if (roomChat.Type == (int)AppEnums.ChatInfoType.UserVsUser)
                            // {
                            //     // Kiểm tra số tin nhắn trong Redis trước
                            //     var messageCount = await _redisChatService.GetMessageCountAsync(roomChat.Code, cancellationToken: cancellationToken);
                                
                            //     // Nếu không có tin nhắn trong Redis, kiểm tra database
                            //     if (messageCount == 0)
                            //     {
                            //         var dbMessageCount = await _chatMessageRepository.Get(
                            //             filter: cm => cm.ChatInfo.Code == roomChat.Code && cm.DeleteDate == null
                            //         ).CountAsync(cancellationToken);
                                    
                            //         if (dbMessageCount == 0)
                            //         {
                            //             // Nếu chưa có tin nhắn, kiểm tra xem có phải bạn bè không
                            //             var otherUserId = await GetOtherUserIdInRoomAsync(roomChat.Code, query.UserId, cancellationToken);
                            //             if (otherUserId.HasValue)
                            //             {
                            //                 var areFriends = await AreFriendsAsync(query.UserId, otherUserId.Value, cancellationToken);
                            //                 if (!areFriends)
                            //                 {
                            //                     // Bỏ qua room này vì chưa có tin nhắn và chưa là bạn bè
                            //                     _logger.LogInformation($"Skipping UserVsUser room {roomChat.Code} - no messages and not friends");
                            //                     continue;
                            //                 }
                            //             }
                            //             else
                            //             {
                            //                 // Không tìm thấy user khác, bỏ qua room
                            //                 _logger.LogInformation($"Skipping UserVsUser room {roomChat.Code} - other user not found");
                            //                 continue;
                            //             }
                            //         }
                            //     }
                            // }
                            
                            validRoomChats.Add(roomChat);
                        }

                        var sortedRoomChats = validRoomChats
                            .OrderByDescending(r => r.UpdateDate)
                            .ThenByDescending(r => r.CreateDate)
                            .ToList();

                        var totalCount = sortedRoomChats.Count;
                        var skip = (int)((query.PageNumber) * query.PageSize);
                        var pagedRoomChats = sortedRoomChats
                            .Skip(skip)
                            .Take((int)query.PageSize)
                            .ToList();

                        foreach (var roomChat in pagedRoomChats)
                        {
                            var unreadCount = await _redisRoomChatService.GetUnreadCountForUserAsync(roomChat.Code, query.UserId, cancellationToken);
                            roomChat.UnreadCount = unreadCount;
                            
                            // Format AvatarRoomChat với đường dẫn đầy đủ nếu chưa có
                            if (!string.IsNullOrEmpty(roomChat.AvatarRoomChat) && !roomChat.AvatarRoomChat.StartsWith("http"))
                            {
                                roomChat.AvatarRoomChat = _urlHelper.BuildAvatarStorageUrl(_config.BaseUrl, roomChat.AvatarRoomChat);
                            }

                            // Thêm thông tin friendship cho UserVsUser chat
                            if (roomChat.Type == (int)AppEnums.ChatInfoType.UserVsUser)
                            {
                                var otherUserId = await GetOtherUserIdInRoomAsync(roomChat.Code, query.UserId, cancellationToken);
                                if (otherUserId.HasValue)
                                {
                                    var (isFriend, friendRequest) = await GetFriendshipInfoAsync(query.UserId, otherUserId.Value, cancellationToken);
                                    roomChat.IsFriend = isFriend;
                                    roomChat.FriendRequest = friendRequest;
                                }
                            }
                        }

                        return new Paged<List<ChatHistoryModel>>(
                            pagedRoomChats, 
                            query.PageNumber, 
                            query.PageSize, 
                            (ulong)totalCount);
                    }
                }
                catch (Exception syncEx)
                {
                    _logger.LogWarning(syncEx, $"Failed to sync user {query.UserId} room chats from database, falling back to database query");
                }

                // Nếu vẫn không có dữ liệu trong Redis, lấy từ database
                // Chuẩn bị keyword không dấu để tìm kiếm
                var normalizedKeyword = !string.IsNullOrEmpty(query.Keyword) ? query.Keyword.RemoveDiacritics() : null;
                
                var paged = await _chatInfoRepository.GetPagination(
                    filter: ci => ci.DeleteDate == null &&
                                 ci.ChatParticipants.Any(cp => cp.UserId == query.UserId && cp.DeleteDate == null) &&
                                 ci.Topic == null && 
                                 (ci.Type == (int)AppEnums.ChatInfoType.UserVsUser || 
                                  ci.Type == (int)AppEnums.ChatInfoType.Group) &&
                                 (string.IsNullOrEmpty(query.Keyword) || 
                                  ci.Title.Contains(query.Keyword) ||
                                  (!string.IsNullOrEmpty(normalizedKeyword) && ci.Title.Contains(normalizedKeyword)) ||
                                  ci.ChatParticipants.Any(cp => cp.DeleteDate == null && cp.User != null && 
                                      (cp.User.Firstname.Contains(query.Keyword) || 
                                       cp.User.Lastname.Contains(query.Keyword) ||
                                       cp.User.UserName.Contains(query.Keyword) ||
                                       (!string.IsNullOrEmpty(normalizedKeyword) && (
                                           cp.User.Firstname.Contains(normalizedKeyword) || 
                                           cp.User.Lastname.Contains(normalizedKeyword) ||
                                           cp.User.UserName.Contains(normalizedKeyword)))))),
                    orderBy: ci => ci.OrderByDescending(c => c.UpdateDate)
                                     .ThenByDescending(c => c.CreateDate),
                    includes: ci => ci.Include(c => c.LastMessage)
                                        .ThenInclude(lm => lm.User)
                                    .Include(c => c.LastMessage)
                                        .ThenInclude(lm => lm.BotInfo)
                                    .Include(c => c.LastMessage)
                                        .ThenInclude(lm => lm.ChatAttachments.Where(ca => ca.DeleteDate == null))
                                    .Include(c => c.ChatParticipants.Where(cp => cp.DeleteDate == null))
                                        .ThenInclude(cp => cp.User),
                    pageNumber: query.PageNumber,
                    pageSize: query.PageSize,
                    cancellationToken: cancellationToken);

                // Sử dụng ProjectToList để map sang ChatHistoryModel
                var chatHistories = paged.ProjectToList<Domain.Entities.ChatInfo, ChatHistoryModel>(_mapper.ConfigurationProvider);

                // Xử lý title cho chat UserVsUser và tính số tin nhắn chưa đọc
                var validChatHistories = new List<ChatHistoryModel>();
                foreach (var chatHistory in chatHistories.Data)
                {
                    var chatInfo = paged.Data.FirstOrDefault(ci => ci.Id == chatHistory.Id);
                    if (chatInfo != null)
                    {
                        // Kiểm tra lại keyword với tìm kiếm không dấu nếu có
                        if (!string.IsNullOrEmpty(query.Keyword))
                        {
                            var matchesKeyword = false;
                            
                            // Kiểm tra title
                            if (!string.IsNullOrEmpty(chatInfo.Title) && chatInfo.Title.ContainsIgnoreDiacritics(query.Keyword))
                            {
                                matchesKeyword = true;
                            }
                            
                            // Kiểm tra tên của các participants
                            if (!matchesKeyword)
                            {
                                var participants = chatInfo.ChatParticipants?.Where(cp => cp.DeleteDate == null && cp.User != null);
                                if (participants != null)
                                {
                                    foreach (var participant in participants)
                                    {
                                        if ((!string.IsNullOrEmpty(participant.User.Firstname) && participant.User.Firstname.ContainsIgnoreDiacritics(query.Keyword)) ||
                                            (!string.IsNullOrEmpty(participant.User.Lastname) && participant.User.Lastname.ContainsIgnoreDiacritics(query.Keyword)) ||
                                            (!string.IsNullOrEmpty(participant.User.UserName) && participant.User.UserName.ContainsIgnoreDiacritics(query.Keyword)))
                                        {
                                            matchesKeyword = true;
                                            break;
                                        }
                                    }
                                }
                            }
                            
                            // Nếu không match keyword, bỏ qua chat history này
                            if (!matchesKeyword)
                            {
                                continue;
                            }
                        }
                        // Kiểm tra và bỏ qua các UserVsUser room chưa có tin nhắn và chưa là bạn bè
                        // if (chatInfo.Type == (int)AppEnums.ChatInfoType.UserVsUser)
                        // {
                        //     var messageCount = await _chatMessageRepository.Get(
                        //         filter: cm => cm.ChatInfoId == chatInfo.Id && cm.DeleteDate == null
                        //     ).CountAsync(cancellationToken);
                            
                        //     if (messageCount == 0)
                        //     {
                        //         // Nếu chưa có tin nhắn, kiểm tra xem có phải bạn bè không
                        //         var otherParticipant = chatInfo.ChatParticipants
                        //             .FirstOrDefault(cp => cp.UserId != query.UserId && cp.DeleteDate == null);
                                
                        //         if (otherParticipant?.UserId != null)
                        //         {
                        //             var areFriends = await AreFriendsAsync(query.UserId, otherParticipant.UserId.Value, cancellationToken);
                        //             if (!areFriends)
                        //             {
                        //                 // Bỏ qua room này vì chưa có tin nhắn và chưa là bạn bè
                        //                 _logger.LogInformation($"Skipping UserVsUser room {chatInfo.Code} - no messages and not friends");
                        //                 continue;
                        //             }
                        //         }
                        //         else
                        //         {
                        //             // Không tìm thấy user khác, bỏ qua room
                        //             _logger.LogInformation($"Skipping UserVsUser room {chatInfo.Code} - other user not found");
                        //             continue;
                        //         }
                        //     }
                        // }

                        // Map AvatarRoomChat từ ChatInfo và format với đường dẫn đầy đủ
                        if (!string.IsNullOrEmpty(chatInfo.AvatarRoomChat) && !chatInfo.AvatarRoomChat.StartsWith("http"))
                        {
                            chatHistory.AvatarRoomChat = _urlHelper.BuildAvatarStorageUrl(_config.BaseUrl, chatInfo.AvatarRoomChat);
                        }
                        
                        // Xử lý title cho chat UserVsUser
                        if (chatInfo.Type == (int)AppEnums.ChatInfoType.UserVsUser)
                        {
                            // Tìm ChatParticipant của user khác (không phải current user)
                            var otherParticipant = chatInfo.ChatParticipants
                                .FirstOrDefault(cp => cp.UserId != query.UserId && cp.DeleteDate == null && cp.User != null);
                            
                            if (otherParticipant?.User != null)
                            {
                                // Set title thành tên của user khác
                                var fullName = $"{otherParticipant.User.Firstname} {otherParticipant.User.Lastname}".Trim();
                                chatHistory.Title = !string.IsNullOrEmpty(fullName) ? fullName : otherParticipant.User.UserName ?? "Unknown User";
                                
                                // Set Gender của đối phương
                                chatHistory.Gender = otherParticipant.User.Gender;
                                
                                // Nếu không có AvatarRoomChat, sử dụng avatar của user khác với đường dẫn đầy đủ
                                if (string.IsNullOrEmpty(chatHistory.AvatarRoomChat) && !string.IsNullOrEmpty(otherParticipant.User.Avatar))
                                {
                                    chatHistory.AvatarRoomChat = _urlHelper.BuildAvatarStorageUrl(_config.BaseUrl, otherParticipant.User.Avatar);
                                }

                                // Thêm thông tin friendship cho UserVsUser chat
                                var (isFriend, friendRequest) = await GetFriendshipInfoAsync(query.UserId, otherParticipant.UserId!.Value, cancellationToken);
                                chatHistory.IsFriend = isFriend;
                                chatHistory.FriendRequest = friendRequest;
                            }
                        }

                        // Tính số tin nhắn chưa đọc và lấy thông tin IsQuiet
                        var currentUserParticipant = chatInfo.ChatParticipants
                            .FirstOrDefault(cp => cp.UserId == query.UserId && cp.DeleteDate == null);
                        
                        if (currentUserParticipant != null)
                        {
                            var lastReadMessageId = currentUserParticipant.LastReadMessageId;
                            
                            chatHistory.UnreadCount = currentUserParticipant.UnreadCount ?? 0;
                            chatHistory.IsQuiet = currentUserParticipant.IsQuiet == 1;
                        }

                        validChatHistories.Add(chatHistory);
                    }
                }

                // Cập nhật lại total count và phân trang cho valid chat histories
                var finalTotalCount = validChatHistories.Count;
                var finalSkip = (int)((query.PageNumber - 1) * query.PageSize);
                var finalPagedChatHistories = validChatHistories
                    .Skip(finalSkip)
                    .Take((int)query.PageSize)
                    .ToList();

                // Lưu kết quả vào Redis để lần sau sử dụng
                try
                {
                    await _redisRoomChatService.SaveUserRoomChatsAsync(query.UserId, finalPagedChatHistories, cancellationToken);
                }
                catch (Exception ex)
                {
                    // Log lỗi nhưng không ảnh hưởng đến kết quả trả về
                    // Có thể thêm logger ở đây nếu cần
                }

                return new Paged<List<ChatHistoryModel>>(
                    finalPagedChatHistories, 
                    query.PageNumber, 
                    query.PageSize, 
                    (ulong)finalTotalCount);
            }

            /// <summary>
            /// Kiểm tra xem hai user có phải là bạn bè không
            /// </summary>
            private async Task<bool> AreFriendsAsync(ulong userId1, ulong userId2, CancellationToken cancellationToken)
            {
                var friendship = await _friendshipRepository.GetOne(
                    filter: f => ((f.UserId == userId1 && f.FriendId == userId2) ||
                                  (f.UserId == userId2 && f.FriendId == userId1)) &&
                                 f.Status == (int)AppEnums.NormalStatus.Active &&
                                 f.DeleteDate == null,
                    cancellationToken: cancellationToken);
                
                return friendship != null;
            }

            /// <summary>
            /// Lấy ID của user khác trong UserVsUser room
            /// </summary>
            private async Task<ulong?> GetOtherUserIdInRoomAsync(string roomCode, ulong currentUserId, CancellationToken cancellationToken)
            {
                var participant = await _chatParticipantRepository.Get(
                    filter: cp => cp.ChatInfo.Code == roomCode && 
                                  cp.UserId != currentUserId && 
                                  cp.DeleteDate == null &&
                                  cp.Status == (int)AppEnums.NormalStatus.Active)
                    .FirstOrDefaultAsync(cancellationToken);
                
                return participant?.UserId;
            }

            /// <summary>
            /// Lấy thông tin friendship cho UserVsUser chat
            /// </summary>
            private async Task<(bool isFriend, FriendRequestModel? friendRequest)> GetFriendshipInfoAsync(ulong userId1, ulong userId2, CancellationToken cancellationToken)
            {
                // Kiểm tra friendship
                var friendship = await _friendshipRepository.GetOne(f => 
                    ((f.UserId == userId1 && f.FriendId == userId2) ||
                     (f.UserId == userId2 && f.FriendId == userId1)) &&
                    f.Status == (int)AppEnums.NormalStatus.Active &&
                    f.DeleteDate == null,
                    cancellationToken: cancellationToken);

                var isFriend = friendship != null;
                FriendRequestModel? friendRequest = null;

                // Nếu chưa là bạn, kiểm tra friend request
                if (!isFriend)
                {
                    var friendRequestEntity = await _friendRequestRepository.GetOne(fr => 
                        ((fr.FromUserId == userId1 && fr.ToUserId == userId2) ||
                         (fr.FromUserId == userId2 && fr.ToUserId == userId1)) &&
                        fr.InviteStatus == (int)AppEnums.InviteStatusType.PENDING &&
                        fr.Status == (int)AppEnums.NormalStatus.Active &&
                        fr.DeleteDate == null,
                        cancellationToken: cancellationToken);

                    if (friendRequestEntity != null)
                    {
                        friendRequest = _mapper.Map<FriendRequestModel>(friendRequestEntity);
                    }
                }

                return (isFriend, friendRequest);
            }
        }
    }
} 