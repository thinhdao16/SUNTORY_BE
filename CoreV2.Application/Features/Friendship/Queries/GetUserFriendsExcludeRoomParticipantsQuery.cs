using AutoMapper;
using CoreV2.Application.Extensions;
using CoreV2.Application.Repositories;
using CoreV2.Domain.Constants;
using CoreV2.Domain.Models.Common;
using CoreV2.Domain.Models.User;
using CoreV2.Domain.Models.Chat;
using MediatR;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using CoreV2.Application.Helpers;
using Microsoft.Extensions.Options;

namespace CoreV2.Application.Features.Friendship.Queries
{
    public class GetUserFriendsExcludeRoomParticipantsQuery : BasePaginationQuery, IRequest<Paged<List<UserListModel>>>
    {
        [FromQuery(Name = "keyword")]
        public string? Keyword { get; set; }

        [FromQuery(Name = "roomChatCode")]
        public string RoomChatCode { get; set; } = string.Empty;

        public class GetUserFriendsExcludeRoomParticipantsQueryHandler : IRequestHandler<GetUserFriendsExcludeRoomParticipantsQuery, Paged<List<UserListModel>>>
        {
            private readonly IFriendshipRepository _friendshipRepository;
            private readonly IUserRepository _userRepository;
            private readonly IChatInfoRepository _chatInfoRepository;
            private readonly IChatParticipantRepository _chatParticipantRepository;
            private readonly IMapper _mapper;
            private readonly Config _config;
            private readonly UrlHelper _urlHelper;

            public GetUserFriendsExcludeRoomParticipantsQueryHandler(
                IFriendshipRepository friendshipRepository,
                IUserRepository userRepository,
                IChatInfoRepository chatInfoRepository,
                IChatParticipantRepository chatParticipantRepository,
                IMapper mapper,
                IOptions<Config> config,
                UrlHelper urlHelper)
            {
                _friendshipRepository = friendshipRepository;
                _userRepository = userRepository;
                _chatInfoRepository = chatInfoRepository;
                _chatParticipantRepository = chatParticipantRepository;
                _mapper = mapper;
                _config = config.Value;
                _urlHelper = urlHelper;
            }

            public async Task<Paged<List<UserListModel>>> Handle(GetUserFriendsExcludeRoomParticipantsQuery query, CancellationToken cancellationToken)
            {
                // Lấy danh sách ID của friends từ friendship relationships
                var friendshipQuery = _friendshipRepository.Get(
                    filter: f => (f.UserId == query.UserId || f.FriendId == query.UserId) 
                               && f.Status == (int)AppEnums.NormalStatus.Active
                               && f.DeleteDate == null
                );

                // Tạo danh sách ID của friends (loại bỏ user hiện tại)
                var friendIds = await friendshipQuery
                    .Select(f => f.UserId == query.UserId ? f.FriendId : f.UserId)
                    .ToListAsync(cancellationToken);

                // Lấy danh sách participants trong room chat cần loại trừ
                var excludeUserIds = new List<ulong>();
                if (!string.IsNullOrEmpty(query.RoomChatCode))
                {
                    var participantUserIds = await _chatParticipantRepository.Get(
                        filter: cp => cp.ChatInfo != null 
                                    && cp.ChatInfo.Code == query.RoomChatCode
                                    && cp.Status == (int)AppEnums.NormalStatus.Active
                                    && cp.DeleteDate == null
                                    && cp.ChatInfo.DeleteDate == null
                    ).Select(cp => cp.UserId)
                     .Where(userId => userId.HasValue)
                     .Select(userId => userId.Value)
                     .ToListAsync(cancellationToken);

                    excludeUserIds = participantUserIds;
                }

                // Chuẩn bị keyword không dấu để tìm kiếm
                var normalizedKeyword = !string.IsNullOrEmpty(query.Keyword) ? query.Keyword.RemoveDiacritics() : null;

                // Lấy thông tin friends với phân trang và tìm kiếm, loại trừ participants trong room chat
                var pagedFriends = await _userRepository.GetPagination(
                    filter: u => friendIds.Contains(u.Id) 
                               && !excludeUserIds.Contains(u.Id) // Loại trừ participants trong room chat
                               && u.Status == (int)AppEnums.NormalStatus.Active
                               && u.DeleteDate == null
                               && (string.IsNullOrEmpty(query.Keyword) || 
                                   // Tìm kiếm với keyword gốc
                                   (u.Firstname != null && u.Firstname.Contains(query.Keyword)) ||
                                   (u.Lastname != null && u.Lastname.Contains(query.Keyword)) ||
                                   ((u.Firstname != null && u.Lastname != null) && 
                                    (u.Firstname + " " + u.Lastname).Contains(query.Keyword)) ||
                                   ((u.Lastname != null && u.Firstname != null) && 
                                    (u.Lastname + " " + u.Firstname).Contains(query.Keyword)) ||
                                   // Tìm kiếm với keyword không dấu
                                   (!string.IsNullOrEmpty(normalizedKeyword) && (
                                       (u.Firstname != null && u.Firstname.Contains(normalizedKeyword)) ||
                                       (u.Lastname != null && u.Lastname.Contains(normalizedKeyword)) ||
                                       ((u.Firstname != null && u.Lastname != null) && 
                                        (u.Firstname + " " + u.Lastname).Contains(normalizedKeyword)) ||
                                       ((u.Lastname != null && u.Firstname != null) && 
                                        (u.Lastname + " " + u.Firstname).Contains(normalizedKeyword))))),
                    orderBy: u => u.OrderBy(x => x.CreateDate),
                    pageNumber: query.PageNumber,
                    pageSize: query.PageSize,
                    cancellationToken: cancellationToken
                );

                // Sử dụng ProjectToList để convert sang UserListModel
                var result = pagedFriends.ProjectToList<Domain.Entities.User, UserListModel>(_mapper.ConfigurationProvider);

                // Bổ sung format Avatar và thông tin RoomChat cho danh sách friends
                foreach (var friend in result.Data)
                {
                    if (!string.IsNullOrEmpty(friend.Avatar))
                    {
                        friend.Avatar = _urlHelper.BuildAvatarStorageUrl(_config.BaseUrl, friend.Avatar);
                    }

                    // Lấy thông tin RoomChat giữa user hiện tại và friend này
                    friend.RoomChat = await GetRoomChatBetweenUsers(query.UserId, friend.Id.Value, cancellationToken);
                }

                return result;
            }

            private async Task<ChatInfoModel?> GetRoomChatBetweenUsers(ulong currentUserId, ulong friendId, CancellationToken cancellationToken)
            {
                try
                {
                    // Tìm ChatInfo có type là UserVsUser
                    var chatInfo = await _chatInfoRepository.Get(
                        filter: c => c.Type == (int)AppEnums.ChatInfoType.UserVsUser
                                   && c.Status == (int)AppEnums.NormalStatus.Active
                                   && c.DeleteDate == null
                                   && c.ChatParticipants.Any(cp => cp.UserId == currentUserId && cp.Status == (int)AppEnums.NormalStatus.Active && cp.DeleteDate == null)
                                   && c.ChatParticipants.Any(cp => cp.UserId == friendId && cp.Status == (int)AppEnums.NormalStatus.Active && cp.DeleteDate == null)
                    ).Include(c => c.ChatParticipants)
                     .ThenInclude(cp => cp.User)
                     .FirstOrDefaultAsync(cancellationToken);

                    if (chatInfo != null)
                    {
                        // Format AvatarRoomChat nếu có
                        string? avatarRoomChat = null;
                        if (!string.IsNullOrEmpty(chatInfo.AvatarRoomChat))
                        {
                            avatarRoomChat = _urlHelper.BuildAvatarStorageUrl(_config.BaseUrl, chatInfo.AvatarRoomChat);
                        }

                        // Xử lý title và avatar cho UserVsUser chat
                        string title = chatInfo.Title;
                        if (chatInfo.Type == (int)AppEnums.ChatInfoType.UserVsUser)
                        {
                            // Tìm thông tin của friend trong chat
                            var friendParticipant = chatInfo.ChatParticipants
                                .FirstOrDefault(cp => cp.UserId == friendId && cp.DeleteDate == null && cp.User != null);
                            
                            if (friendParticipant?.User != null)
                            {
                                // Sử dụng tên của friend làm title
                                string fullName = $"{friendParticipant.User.Firstname} {friendParticipant.User.Lastname}".Trim();
                                title = !string.IsNullOrEmpty(fullName) ? fullName : friendParticipant.User.UserName ?? "";
                                
                                // Sử dụng avatar của friend nếu không có AvatarRoomChat
                                if (string.IsNullOrEmpty(avatarRoomChat) && !string.IsNullOrEmpty(friendParticipant.User.Avatar))
                                {
                                    avatarRoomChat = _urlHelper.BuildAvatarStorageUrl(_config.BaseUrl, friendParticipant.User.Avatar);
                                }
                            }
                        }

                        return new ChatInfoModel
                        {
                            Id = chatInfo.Id,
                            Code = chatInfo.Code,
                            Title = title,
                            AvatarRoomChat = avatarRoomChat,
                            Type = chatInfo.Type,
                            Topic = chatInfo.Topic,
                            Status = chatInfo.Status,
                            CreateDate = chatInfo.CreateDate,
                            IsFriend = true // Đã là friend nên mặc định là true
                        };
                    }

                    return null;
                }
                catch (Exception)
                {
                    // Log error nếu cần
                    return null;
                }
            }
        }
    }
} 