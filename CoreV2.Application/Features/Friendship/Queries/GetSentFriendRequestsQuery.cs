using AutoMapper;
using CoreV2.Application.Helpers;
using CoreV2.Application.Repositories;
using CoreV2.Domain.Constants;
using CoreV2.Domain.Models.Common;
using CoreV2.Domain.Models.User;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Microsoft.AspNetCore.Mvc;

namespace CoreV2.Application.Features.Friendship.Queries
{
    public class GetSentFriendRequestsQuery : BasePaginationQuery, IRequest<Paged<List<FriendRequestListModel>>>
    {
        [FromQuery(Name = "keyword")]
        public string? Keyword { get; set; }
        
        [FromQuery(Name = "inviteStatus")]
        public int? InviteStatus { get; set; }

        public class GetSentFriendRequestsQueryHandler : IRequestHandler<GetSentFriendRequestsQuery, Paged<List<FriendRequestListModel>>>
        {
            private readonly IFriendRequestRepository _friendRequestRepository;
            private readonly IMapper _mapper;
            private readonly Config _config;
            private readonly UrlHelper _urlHelper;

            public GetSentFriendRequestsQueryHandler(
                IFriendRequestRepository friendRequestRepository,
                IMapper mapper,
                IOptions<Config> config,
                UrlHelper urlHelper)
            {
                _friendRequestRepository = friendRequestRepository;
                _mapper = mapper;
                _config = config.Value;
                _urlHelper = urlHelper;
            }

            public async Task<Paged<List<FriendRequestListModel>>> Handle(GetSentFriendRequestsQuery query, CancellationToken cancellationToken)
            {
                // Lấy danh sách friend requests mà user đã gửi đi
                var paged = await _friendRequestRepository.GetPagination(
                    filter: fr => fr.FromUserId == query.UserId 
                                && fr.Status == (int)AppEnums.NormalStatus.Active
                                && fr.DeleteDate == null
                                && (query.InviteStatus == null || fr.InviteStatus == query.InviteStatus)
                                && (string.IsNullOrEmpty(query.Keyword) || 
                                    (fr.ToUser.Firstname != null && fr.ToUser.Firstname.Contains(query.Keyword)) ||
                                    (fr.ToUser.Lastname != null && fr.ToUser.Lastname.Contains(query.Keyword)) ||
                                    (fr.ToUser.Firstname != null && fr.ToUser.Lastname != null && 
                                     (fr.ToUser.Firstname + " " + fr.ToUser.Lastname).Contains(query.Keyword))),
                    orderBy: a => a.OrderByDescending(c => c.CreateDate),
                    pageNumber: query.PageNumber,
                    pageSize: query.PageSize,
                    includes: q => q.Include(fr => fr.FromUser).Include(fr => fr.ToUser)
                );

                var friendRequests = paged.ProjectToList<Domain.Entities.FriendRequest, FriendRequestListModel>(_mapper.ConfigurationProvider);

                // Bổ sung format Avatar cho FromUser và ToUser
                foreach (var friendRequest in friendRequests.Data)
                {
                    if (friendRequest.FromUser != null && !string.IsNullOrEmpty(friendRequest.FromUser.Avatar))
                    {
                        friendRequest.FromUser.Avatar = _urlHelper.BuildAvatarStorageUrl(_config.BaseUrl, friendRequest.FromUser.Avatar);
                    }

                    if (friendRequest.ToUser != null && !string.IsNullOrEmpty(friendRequest.ToUser.Avatar))
                    {
                        friendRequest.ToUser.Avatar = _urlHelper.BuildAvatarStorageUrl(_config.BaseUrl, friendRequest.ToUser.Avatar);
                    }
                }

                return friendRequests;
            }
        }
    }
} 