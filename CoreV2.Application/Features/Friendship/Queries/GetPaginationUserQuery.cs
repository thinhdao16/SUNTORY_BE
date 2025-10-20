using AutoMapper;
using CoreV2.Application.Extensions;
using CoreV2.Application.Features.Friendship.Predicates;
using CoreV2.Application.Helpers;
using CoreV2.Application.Repositories;
using CoreV2.Application.Services;
using CoreV2.Domain.Constants;
using CoreV2.Domain.Filters.User;
using CoreV2.Domain.Models.Common;
using CoreV2.Domain.Models.User;
using CoreV2.Domain.Models.Chat;
using MediatR;
using Microsoft.AspNetCore.Mvc;
using System;
using System.Linq;
using System.Collections.Generic;
using System.Threading.Tasks;
using System.Threading;
using CoreV2.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace CoreV2.Application.Features.Friendship.Queries
{
    public class GetPaginationUserQuery : BasePaginationQuery, IRequest<Paged<List<UserListModel>>>
    {
        [FromQuery(Name = "keyword")]
        public string? Keyword { get; set; }
        public string? SortBy { get; set; }
        public string? SortOrder { get; set; }

        public class GetPaginationUserQueryHandler : IRequestHandler<GetPaginationUserQuery, Paged<List<UserListModel>>>
        {
            private readonly IUserRepository _userRepository;
            private readonly IFriendshipRepository _friendshipRepository;
            private readonly IFriendRequestRepository _friendRequestRepository;
            private readonly IChatInfoRepository _chatInfoRepository;
            private readonly IChatParticipantRepository _chatParticipantRepository;
            private readonly IMapper _mapper;
            private readonly Config _config;
            private readonly IUserContextService _userContextService;
            private readonly UrlHelper _urlHelper;

            public GetPaginationUserQueryHandler(IUserRepository userRepository,
                IFriendshipRepository friendshipRepository,
                IFriendRequestRepository friendRequestRepository,
                IChatInfoRepository chatInfoRepository,
                IChatParticipantRepository chatParticipantRepository,
                IMapper mapper,
                Microsoft.Extensions.Options.IOptions<Config> config,
                IUserContextService userContextService,
                UrlHelper urlHelper)
            {
                _userRepository = userRepository;
                _friendshipRepository = friendshipRepository;
                _friendRequestRepository = friendRequestRepository;
                _chatInfoRepository = chatInfoRepository;
                _chatParticipantRepository = chatParticipantRepository;
                _mapper = mapper;
                _config = config.Value;
                _userContextService = userContextService;
                _urlHelper = urlHelper;
            }

            public async Task<Paged<List<UserListModel>>> Handle(GetPaginationUserQuery query, CancellationToken cancellationToken)
            {
                var currentUserId = _userContextService.UserId;
                
                // Tạo UserQueryFilter với normalized keyword để hỗ trợ tìm kiếm không dấu
                var userFilter = _mapper.Map<UserQueryFilter>(query);
                if (!string.IsNullOrEmpty(query.Keyword))
                {
                    userFilter.NormalizedKeyword = query.Keyword.RemoveDiacritics();
                }
                
                var predicate = UserPredicate.BaseQueryFilter(userFilter);
                var orderBy = UserPredicate.GetOrderBy(query.SortBy, query.SortOrder);

                var paged = await _userRepository.GetPagination(
                    filter: predicate,
                    orderBy: orderBy,
                    pageNumber: query.PageNumber,
                    pageSize: query.PageSize);

                var users = paged.ProjectToList<Domain.Entities.User, UserListModel>(_mapper.ConfigurationProvider);

                // Loại bỏ user hiện tại khỏi danh sách
                users.Data = users.Data.Where(u => u.Id != currentUserId).ToList();

                // Lấy danh sách friendship của user hiện tại
                var friendships = _friendshipRepository.Get(f => 
                    (f.UserId == currentUserId || f.FriendId == currentUserId) && 
                    f.Status == (int)AppEnums.NormalStatus.Active);

                var friendIds = friendships.Select(f => 
                    f.UserId == currentUserId ? f.FriendId : f.UserId).ToList();

                // Lấy danh sách friend requests giữa current user và các user khác
                var friendRequests = _friendRequestRepository.Get(fr => 
                    ((fr.FromUserId == currentUserId && users.Data.Select(u => u.Id).Contains(fr.ToUserId)) ||
                     (fr.ToUserId == currentUserId && users.Data.Select(u => u.Id).Contains(fr.FromUserId))) &&
                    fr.Status == (int)AppEnums.NormalStatus.Active);

                // Tạo dictionary để map friend request theo user ID và lưu thông tin về hướng
                var friendRequestDict = new Dictionary<ulong, FriendRequest>();
                foreach (var fr in friendRequests)
                {
                    var otherUserId = fr.FromUserId == currentUserId ? fr.ToUserId : fr.FromUserId;
                    friendRequestDict[otherUserId] = fr;
                }

                // Bổ sung format Avatar, kiểm tra friendship và thêm thông tin RoomChat
                foreach (var user in users.Data)
                {
                    if (!string.IsNullOrEmpty(user.Avatar))
                    {
                        user.Avatar = _urlHelper.BuildAvatarStorageUrl(_config.BaseUrl, user.Avatar);
                    }
                    
                    // Kiểm tra friendship status
                    user.IsFriend = friendIds.Contains(user.Id.Value);
                    
                    // Thêm thông tin friend request nếu có
                    if (friendRequestDict.TryGetValue(user.Id.Value, out var friendRequest))
                    {
                        user.FriendRequest = _mapper.Map<FriendRequestListModel>(friendRequest);
                        // Xác định user hiện tại có phải là người gửi request hay không
                        user.IsRequestSender = friendRequest.FromUserId == currentUserId;
                    }

                    // Lấy thông tin RoomChat giữa user hiện tại và user này
                    user.RoomChat = await GetRoomChatBetweenUsers(currentUserId, user.Id.Value, cancellationToken);
                }

                return users;
            }

            private async Task<ChatInfoModel?> GetRoomChatBetweenUsers(ulong currentUserId, ulong otherUserId, CancellationToken cancellationToken)
            {
                try
                {
                    // Tìm ChatInfo có type là UserVsUser
                    var chatInfo = await _chatInfoRepository.Get(
                        filter: c => c.Type == (int)AppEnums.ChatInfoType.UserVsUser
                                   && c.Status == (int)AppEnums.NormalStatus.Active
                                   && c.DeleteDate == null
                                   && c.ChatParticipants.Any(cp => cp.UserId == currentUserId && cp.Status == (int)AppEnums.NormalStatus.Active && cp.DeleteDate == null)
                                   && c.ChatParticipants.Any(cp => cp.UserId == otherUserId && cp.Status == (int)AppEnums.NormalStatus.Active && cp.DeleteDate == null)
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
                            // Tìm thông tin của user khác trong chat
                            var otherParticipant = chatInfo.ChatParticipants
                                .FirstOrDefault(cp => cp.UserId == otherUserId && cp.DeleteDate == null && cp.User != null);
                            
                            if (otherParticipant?.User != null)
                            {
                                // Sử dụng tên của user khác làm title
                                string fullName = $"{otherParticipant.User.Firstname} {otherParticipant.User.Lastname}".Trim();
                                title = !string.IsNullOrEmpty(fullName) ? fullName : otherParticipant.User.UserName ?? "";
                                
                                // Sử dụng avatar của user khác nếu không có AvatarRoomChat
                                if (string.IsNullOrEmpty(avatarRoomChat) && !string.IsNullOrEmpty(otherParticipant.User.Avatar))
                                {
                                    avatarRoomChat = _urlHelper.BuildAvatarStorageUrl(_config.BaseUrl, otherParticipant.User.Avatar);
                                }
                            }
                        }

                        // Kiểm tra friendship status để set IsFriend
                        bool isFriend = await _friendshipRepository.GetOne(f => 
                            ((f.UserId == currentUserId && f.FriendId == otherUserId) ||
                             (f.UserId == otherUserId && f.FriendId == currentUserId)) &&
                            f.Status == (int)AppEnums.NormalStatus.Active) != null;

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
                            IsFriend = isFriend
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