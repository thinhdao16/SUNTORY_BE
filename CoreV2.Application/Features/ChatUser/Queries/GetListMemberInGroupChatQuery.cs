using AutoMapper;
using AutoMapper.QueryableExtensions;
using CoreV2.Application.Repositories;
using CoreV2.Domain.Constants;
using CoreV2.Domain.Models.Chat;
using CoreV2.Domain.Models.Common;
using MediatR;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using CoreV2.Application.Helpers;

namespace CoreV2.Application.Features.ChatUser.Queries
{
    public class GetListMemberInGroupChatQuery : BaseFields, IRequest<List<ChatParticipantListModel>?>
    {
        [FromQuery(Name = "chatCode")]
        public string ChatCode { get; set; } = string.Empty;

        public class GetListMemberInGroupChatQueryHandler : IRequestHandler<GetListMemberInGroupChatQuery, List<ChatParticipantListModel>?>
        {
            private readonly IChatParticipantRepository _chatParticipantRepository;
            private readonly IChatInfoRepository _chatInfoRepository;
            private readonly IMapper _mapper;
            private readonly Config _config;
            private readonly UrlHelper _urlHelper;

            public GetListMemberInGroupChatQueryHandler(
                IChatParticipantRepository chatParticipantRepository,
                IChatInfoRepository chatInfoRepository,
                IMapper mapper,
                IOptions<Config> config,
                UrlHelper urlHelper)
            {
                _chatParticipantRepository = chatParticipantRepository;
                _chatInfoRepository = chatInfoRepository;
                _mapper = mapper;
                _config = config.Value;
                _urlHelper = urlHelper;
            }

            public async Task<List<ChatParticipantListModel>?> Handle(GetListMemberInGroupChatQuery query, CancellationToken cancellationToken)
            {
                // Tìm ChatInfo theo Code
                var chatInfo = await _chatInfoRepository.Get(
                    filter: ci => ci.Code == query.ChatCode && ci.DeleteDate == null)
                    .FirstOrDefaultAsync(cancellationToken);

                if (chatInfo == null)
                {
                    return null;
                }

                // Kiểm tra quyền của User thông qua ChatParticipant
                var hasPermission = await _chatParticipantRepository.Get(
                    filter: cp => cp.ChatInfoId == chatInfo.Id 
                                 && cp.UserId == query.UserId 
                                 && cp.DeleteDate == null)
                    .AnyAsync(cancellationToken);

                if (!hasPermission)
                {
                    return null;
                }

                // Lấy danh sách tất cả participants trong group chat
                var participants = await _chatParticipantRepository.Get(
                    filter: cp => cp.ChatInfoId == chatInfo.Id 
                                 && cp.DeleteDate == null
                                 && cp.Status == Convert.ToInt32(AppEnums.NormalStatus.Active),
                    orderBy: cp => cp.OrderByDescending(c => c.IsAdmin).ThenBy(c => c.CreateDate),
                    includes: query => query.Include(cp => cp.User)
                                           .Include(cp => cp.BotInfo)
                                           .Include(cp => cp.ChatInfo))
                    .ProjectTo<ChatParticipantListModel>(_mapper.ConfigurationProvider)
                    .ToListAsync(cancellationToken);

                foreach (var participant in participants)
                {
                    // Xử lý UserAvatar
                    if (!string.IsNullOrEmpty(participant.User?.Avatar))
                    {
                        participant.User.Avatar = _urlHelper.BuildAvatarStorageUrl(_config.BaseUrl, participant.User.Avatar);
                    }
                }

                return participants;
            }
        }
    }
} 