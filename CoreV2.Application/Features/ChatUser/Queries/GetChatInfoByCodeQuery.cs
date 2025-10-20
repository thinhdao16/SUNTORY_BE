using AutoMapper;
using CoreV2.Application.Repositories;
using CoreV2.Application.Services;
using CoreV2.Domain.Constants;
using CoreV2.Domain.Entities;
using CoreV2.Domain.Models.Chat;
using CoreV2.Domain.Models.Common;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using CoreV2.Application.Helpers;

namespace CoreV2.Application.Features.ChatUser.Queries
{
    public class GetChatInfoByCodeQuery : BaseFields, IRequest<ChatInfoDetailModel?>
    {
        public string ChatCode { get; set; } = null!;

        public class GetChatInfoByCodeQueryHandler : IRequestHandler<GetChatInfoByCodeQuery, ChatInfoDetailModel?>
        {
            private readonly IChatInfoRepository _chatInfoRepository;
            private readonly IChatParticipantRepository _chatParticipantRepository;
            private readonly IFriendshipRepository _friendshipRepository;
            private readonly IFriendRequestRepository _friendRequestRepository;
            private readonly IChatMessageRepository _chatMessageRepository;
            private readonly IRedisRoomChatService _redisRoomChatService;
            private readonly IMapper _mapper;
            private readonly ILogger<GetChatInfoByCodeQueryHandler> _logger;
            private readonly Config _config;
            private readonly UrlHelper _urlHelper;

            public GetChatInfoByCodeQueryHandler(
                IChatInfoRepository chatInfoRepository,
                IChatParticipantRepository chatParticipantRepository,
                IFriendshipRepository friendshipRepository,
                IFriendRequestRepository friendRequestRepository,
                IChatMessageRepository chatMessageRepository,
                IRedisRoomChatService redisRoomChatService,
                IMapper mapper,
                ILogger<GetChatInfoByCodeQueryHandler> logger,
                IOptions<Config> config,
                UrlHelper urlHelper)
            {
                _chatInfoRepository = chatInfoRepository;
                _chatParticipantRepository = chatParticipantRepository;
                _friendshipRepository = friendshipRepository;
                _friendRequestRepository = friendRequestRepository;
                _chatMessageRepository = chatMessageRepository;
                _redisRoomChatService = redisRoomChatService;
                _mapper = mapper;
                _logger = logger;
                _config = config.Value;
                _urlHelper = urlHelper;
            }

            public async Task<ChatInfoDetailModel?> Handle(GetChatInfoByCodeQuery request, CancellationToken cancellationToken)
            {
                try
                {
                    // Thử lấy thông tin từ Redis trước
                    var redisRoomChat = await _redisRoomChatService.GetRoomChatAsync(request.ChatCode, cancellationToken);
                    
                    ChatInfo? chatInfo = null;
                    
                    if (redisRoomChat != null)
                    {
                        _logger.LogInformation("Retrieved room chat {ChatCode} from Redis", request.ChatCode);
                        
                        // Lấy ChatInfo từ database để có thông tin đầy đủ
                        chatInfo = await _chatInfoRepository.GetOne(c => c.Code == request.ChatCode);
                        if (chatInfo == null)
                        {
                            _logger.LogWarning("ChatInfo with code {ChatCode} not found in database", request.ChatCode);
                            return null;
                        }
                    }
                    else
                    {
                        _logger.LogInformation("Room chat {ChatCode} not found in Redis, fetching from database", request.ChatCode);
                        
                        // Lấy thông tin ChatInfo từ database
                        chatInfo = await _chatInfoRepository.GetOne(c => c.Code == request.ChatCode);
                        if (chatInfo == null)
                        {
                            _logger.LogWarning("ChatInfo with code {ChatCode} not found", request.ChatCode);
                            return null;
                        }
                        
                        // Lưu vào Redis để lần sau có thể lấy nhanh hơn
                        try
                        {
                            var chatHistoryModel = _mapper.Map<ChatHistoryModel>(chatInfo);
                            await _redisRoomChatService.SaveRoomChatAsync(request.ChatCode, chatHistoryModel, cancellationToken);
                            _logger.LogInformation("Saved room chat {ChatCode} to Redis", request.ChatCode);
                        }
                        catch (Exception ex)
                        {
                            _logger.LogWarning(ex, "Failed to save room chat {ChatCode} to Redis", request.ChatCode);
                        }
                    }

                    // Kiểm tra user có quyền truy cập chat room không
                    var participant = await _chatParticipantRepository.GetOne(p => 
                        p.ChatInfoId == chatInfo.Id && 
                        p.UserId == request.UserId && 
                        p.Status == (int)AppEnums.NormalStatus.Active);

                    if (participant == null)
                    {
                        _logger.LogWarning("User {UserId} does not have access to chat room {ChatCode}", request.UserId, request.ChatCode);
                        return null;
                    }

                    // Lấy danh sách participants
                    var participants = await _chatParticipantRepository.Get(p => 
                        p.ChatInfoId == chatInfo.Id && 
                        p.Status == (int)AppEnums.NormalStatus.Active,
                        includes: q => q
                            .Include(p => p.User)
                            .Include(p => p.BotInfo)
                            .Include(p => p.ChatInfo))
                        .ToListAsync(cancellationToken);

                    // Lấy last message nếu có
                    ChatMessageListModel? lastMessage = null;
                    if (chatInfo.LastMessageId.HasValue)
                    {
                        var lastMessageEntity = await _chatMessageRepository.GetOne(m => m.Id == chatInfo.LastMessageId);
                        if (lastMessageEntity != null)
                        {
                            lastMessage = _mapper.Map<ChatMessageListModel>(lastMessageEntity);
                            
                            // Xử lý avatar cho last message
                            if (!string.IsNullOrEmpty(lastMessage.UserAvatar))
                            {
                                lastMessage.UserAvatar = _urlHelper.BuildAvatarStorageUrl(_config.BaseUrl, lastMessage.UserAvatar);
                            }
                        }
                    }

                    var result = _mapper.Map<ChatInfoDetailModel>(chatInfo);
                    
                    // Xử lý avatar cho participants
                    var participantsList = _mapper.Map<List<ChatParticipantListModel>>(participants);
                    foreach (var participantModel in participantsList)
                    {
                        if (participantModel.User != null && !string.IsNullOrEmpty(participantModel.User.Avatar))
                        {
                            participantModel.User.Avatar = _urlHelper.BuildAvatarStorageUrl(_config.BaseUrl, participantModel.User.Avatar);
                        }
                    }
                    result.Participants = participantsList;
                    result.LastMessage = lastMessage;

                    // Xử lý avatar và title cho UserVsUser chat
                    if (chatInfo.Type == (int)AppEnums.ChatInfoType.UserVsUser)
                    {
                        var userParticipants = participants.Where(p => p.UserId.HasValue && p.UserId != request.UserId).ToList();
                        if (userParticipants.Any())
                        {
                            var otherUser = userParticipants.First().User;
                            if (otherUser != null)
                            {
                                // Thay đổi title thành tên của user khác
                                string fullName = $"{otherUser.Firstname} {otherUser.Lastname}";
                                result.Title = fullName;
                                
                                // Thay đổi avatar thành avatar của user khác
                                if (!string.IsNullOrEmpty(otherUser.Avatar))
                                {
                                    result.AvatarRoomChat = _urlHelper.BuildAvatarStorageUrl(_config.BaseUrl, otherUser.Avatar);
                                }
                            }
                        }
                    }

                    // Nếu là UserVsUser chat, lấy thông tin friendship
                    if (chatInfo.Type == (int)AppEnums.ChatInfoType.UserVsUser)
                    {
                        var userParticipants = participants.Where(p => p.UserId.HasValue && p.UserId != request.UserId).ToList();
                        if (userParticipants.Any())
                        {
                            var otherUserId = userParticipants.First().UserId!.Value;

                            // Kiểm tra friendship
                            var friendship = await _friendshipRepository.GetOne(f => 
                                ((f.UserId == request.UserId && f.FriendId == otherUserId) ||
                                 (f.UserId == otherUserId && f.FriendId == request.UserId)) &&
                                f.Status == (int)AppEnums.NormalStatus.Active);

                            result.IsFriend = friendship != null;

                            // Lấy friend request nếu chưa là bạn
                            if (!result.IsFriend.Value)
                            {
                                var friendRequest = await _friendRequestRepository.GetOne(fr => 
                                    ((fr.FromUserId == request.UserId && fr.ToUserId == otherUserId) ||
                                     (fr.FromUserId == otherUserId && fr.ToUserId == request.UserId)) &&
                                    fr.InviteStatus == (int)AppEnums.InviteStatusType.PENDING &&
                                    fr.Status == (int)AppEnums.NormalStatus.Active);

                                if (friendRequest != null)
                                {
                                    result.FriendRequest = _mapper.Map<FriendRequestModel>(friendRequest);
                                }
                            }
                        }
                    }

                    // Cập nhật Redis với thông tin mới nhất
                    try
                    {
                        var chatHistoryModel = _mapper.Map<ChatHistoryModel>(chatInfo!);
                        await _redisRoomChatService.UpdateRoomChatAsync(request.ChatCode, chatHistoryModel, cancellationToken);
                        _logger.LogInformation("Updated room chat {ChatCode} in Redis", request.ChatCode);
                    }
                    catch (Exception ex)
                    {
                        _logger.LogWarning(ex, "Failed to update room chat {ChatCode} in Redis", request.ChatCode);
                    }

                    return result;
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Error getting chat info by code {ChatCode} for user {UserId}", request.ChatCode, request.UserId);
                    throw;
                }
            }
        }
    }
} 