using AutoMapper;
using CoreV2.Application.Repositories;
using CoreV2.Domain.Models.Chat;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using CoreV2.Application.Helpers;
using CoreV2.Domain.Constants;
using CoreV2.Domain.Models.Common;

namespace CoreV2.Application.Features.ChatBot.Queries
{
    public class GetChatMessageByCodeQuery : IRequest<ChatMessageListModel?>
    {
        [FromQuery(Name = "code")]
        public string Code { get; set; }
        
        public ulong UserId { get; set; }

        public class GetChatMessageByCodeQueryHandler : IRequestHandler<GetChatMessageByCodeQuery, ChatMessageListModel?>
        {
            private readonly IChatMessageRepository _chatMessageRepository;
            private readonly IChatParticipantRepository _chatParticipantRepository;
            private readonly IMapper _mapper;
            private readonly Config _config;
            private readonly UrlHelper _urlHelper;

            public GetChatMessageByCodeQueryHandler(
                IChatMessageRepository chatMessageRepository,
                IChatParticipantRepository chatParticipantRepository,
                IMapper mapper,
                IOptions<Config> config,
                UrlHelper urlHelper)
            {
                _chatMessageRepository = chatMessageRepository;
                _chatParticipantRepository = chatParticipantRepository;
                _mapper = mapper;
                _config = config.Value;
                _urlHelper = urlHelper;
            }

            public async Task<ChatMessageListModel?> Handle(GetChatMessageByCodeQuery request, CancellationToken cancellationToken)
            {
                // Lấy ChatMessage theo Id
                var chatMessage = await _chatMessageRepository.Get(
                    filter: cm => cm.Code == request.Code && cm.DeleteDate == null,
                    includes: query => query
                        .Include(cm => cm.ChatInfo)
                        .Include(cm => cm.User)
                        .Include(cm => cm.BotInfo)
                        .Include(cm => cm.ChatAttachments.Where(ca => ca.DeleteDate == null))
                        .Include(cm => cm.ReplyToMessage)
                            .ThenInclude(rtm => rtm.User)
                        .Include(cm => cm.ReplyToMessage)
                            .ThenInclude(rtm => rtm.BotInfo))
                    .FirstOrDefaultAsync(cancellationToken);

                if (chatMessage == null)
                {
                    return null;
                }

                // Kiểm tra xem user có quyền truy cập ChatMessage này không
                // bằng cách kiểm tra user có trong ChatParticipant của ChatInfo này không
                var hasAccess = await _chatParticipantRepository.Get(
                    filter: cp => cp.ChatInfoId == chatMessage.ChatInfoId 
                                  && cp.UserId == request.UserId 
                                  && cp.DeleteDate == null)
                    .AnyAsync(cancellationToken);

                if (!hasAccess)
                {
                    return null;
                }

                // Map ChatMessage sang ChatMessageListModel
                var result = _mapper.Map<ChatMessageListModel>(chatMessage);
                
                // Thêm đường dẫn đầy đủ cho UserAvatar
                if (!string.IsNullOrEmpty(result.UserAvatar))
                {
                    result.UserAvatar = _urlHelper.BuildAvatarStorageUrl(_config.BaseUrl, result.UserAvatar);
                }

                // Thêm đường dẫn đầy đủ cho BotAvatarUrl (nếu nó chỉ là tên file)
                if (!string.IsNullOrEmpty(result.BotAvatarUrl) && !result.BotAvatarUrl.StartsWith("http"))
                {
                    result.BotAvatarUrl = _urlHelper.BuildAvatarStorageUrl(_config.BaseUrl, result.BotAvatarUrl);
                }

                // Thêm đường dẫn đầy đủ cho ChatAttachment FileUrl
                if (result.ChatAttachments != null && result.ChatAttachments.Count > 0)
                {
                    foreach (var attachment in result.ChatAttachments)
                    {
                        if (!string.IsNullOrEmpty(attachment.FileUrl) && !attachment.FileUrl.StartsWith("http"))
                        {
                            attachment.FileUrl = _urlHelper.BuildFileChatStorageUrl(_config.BaseUrl, attachment.FileUrl);
                        }
                    }
                }
                
                return result;
            }
        }
    }
} 