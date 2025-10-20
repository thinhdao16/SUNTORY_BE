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
using System.Linq.Expressions;

namespace CoreV2.Application.Features.Friendship.Queries
{
    public class GetReceivedFriendRequestsQuery : BasePaginationQuery, IRequest<Paged<List<FriendRequestListModel>>>
    {
        [FromQuery(Name = "keyword")]
        public string? Keyword { get; set; }
        
        [FromQuery(Name = "inviteStatus")]
        public int? InviteStatus { get; set; }

        public class GetReceivedFriendRequestsQueryHandler : IRequestHandler<GetReceivedFriendRequestsQuery, Paged<List<FriendRequestListModel>>>
        {
            private readonly IFriendRequestRepository _friendRequestRepository;
            private readonly IMapper _mapper;
            private readonly Config _config;
            private readonly UrlHelper _urlHelper;

            public GetReceivedFriendRequestsQueryHandler(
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

            public async Task<Paged<List<FriendRequestListModel>>> Handle(GetReceivedFriendRequestsQuery query, CancellationToken cancellationToken)
            {
                // Lấy danh sách friend requests mà user nhận được
                var paged = await _friendRequestRepository.GetPagination(
                    filter: fr => fr.ToUserId == query.UserId 
                                && fr.Status == (int)AppEnums.NormalStatus.Active
                                && fr.DeleteDate == null
                                && (query.InviteStatus == null || fr.InviteStatus == query.InviteStatus)
                                && (string.IsNullOrEmpty(query.Keyword) || 
                                    (fr.FromUser.Firstname != null && fr.FromUser.Firstname.Contains(query.Keyword)) ||
                                    (fr.FromUser.Lastname != null && fr.FromUser.Lastname.Contains(query.Keyword)) ||
                                    (fr.FromUser.Firstname != null && fr.FromUser.Lastname != null && 
                                     (fr.FromUser.Firstname + " " + fr.FromUser.Lastname).Contains(query.Keyword))),
                    orderBy: a => a.OrderByDescending(c => c.CreateDate),
                    pageNumber: query.PageNumber,
                    pageSize: query.PageSize,
                    includes: q => q.Include(fr => fr.FromUser).Include(fr => fr.ToUser)
                );

                var friendRequestsList = paged.ProjectToList<Domain.Entities.FriendRequest, FriendRequestListModel>(_mapper.ConfigurationProvider);

                // Bổ sung format Avatar cho FromUser và ToUser
                foreach (var friendRequest in friendRequestsList.Data)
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

                return friendRequestsList;
            }
        }
    }
} 