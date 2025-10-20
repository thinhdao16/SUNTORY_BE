using AutoMapper;
using CoreV2.Application.Repositories;
using CoreV2.Domain.Models.Chat;
using CoreV2.Domain.Models.Common;
using MediatR;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using CoreV2.Application.Helpers;
using Microsoft.Extensions.Options;
using CoreV2.Domain.Constants;

namespace CoreV2.Application.Features.ChatBot.Queries
{
    public class GetChatMessagesByChatCodeQuery : BasePaginationQuery, IRequest<Paged<List<ChatMessageListModel>>?>
    {
        [FromQuery(Name = "chatCode")]
        public string ChatCode { get; set; } = string.Empty;

        public class GetChatMessagesByChatCodeQueryHandler : IRequestHandler<GetChatMessagesByChatCodeQuery, Paged<List<ChatMessageListModel>>?>
        {
            private readonly IChatMessageRepository _chatMessageRepository;
            private readonly IChatParticipantRepository _chatParticipantRepository;
            private readonly IChatInfoRepository _chatInfoRepository;
            private readonly IMapper _mapper;
            private readonly Config _config;
            private readonly UrlHelper _urlHelper;

            public GetChatMessagesByChatCodeQueryHandler(
                IChatMessageRepository chatMessageRepository,
                IChatParticipantRepository chatParticipantRepository,
                IChatInfoRepository chatInfoRepository,
                IMapper mapper,
                IOptions<Config> config,
                UrlHelper urlHelper)
            {
                _chatMessageRepository = chatMessageRepository;
                _chatParticipantRepository = chatParticipantRepository;
                _chatInfoRepository = chatInfoRepository;
                _mapper = mapper;
                _config = config.Value;
                _urlHelper = urlHelper;
            }

            public async Task<Paged<List<ChatMessageListModel>>?> Handle(GetChatMessagesByChatCodeQuery query, CancellationToken cancellationToken)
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

                // Lấy danh sách ChatMessage với phân trang
                var paged = await _chatMessageRepository.GetPagination(
                    filter: cm => cm.ChatInfoId == chatInfo.Id && cm.DeleteDate == null,
                    orderBy: cm => cm.OrderByDescending(c => c.Id),
                    includes: query => query.Include(cm => cm.User)
                                           .Include(cm => cm.BotInfo)
                                           .Include(cm => cm.ChatAttachments)
                                           .Include(cm => cm.ChatInfo), // Include ChatInfo để mapping
                    pageNumber: query.PageNumber,
                    pageSize: query.PageSize);

                var chatMessages = paged.ProjectToList<Domain.Entities.ChatMessage, ChatMessageListModel>(_mapper.ConfigurationProvider);

                // Xử lý đường dẫn đầy đủ cho avatar và attachments
                if (chatMessages?.Data != null && chatMessages.Data.Count > 0)
                {
                    foreach (var message in chatMessages.Data)
                    {
                        // Xóa đoạn text từ [STAGE] đến [RESPONSE] nếu có
                        if (!string.IsNullOrEmpty(message.MessageText))
                        {
                            message.MessageText = RemoveStageResponseText(message.MessageText);
                        }

                        // Thêm đường dẫn đầy đủ cho UserAvatar
                        if (!string.IsNullOrEmpty(message.UserAvatar))
                        {
                            message.UserAvatar = _urlHelper.BuildAvatarStorageUrl(_config.BaseUrl, message.UserAvatar);
                        }

                        // Thêm đường dẫn đầy đủ cho BotAvatarUrl (nếu nó chỉ là tên file)
                        if (!string.IsNullOrEmpty(message.BotAvatarUrl) && !message.BotAvatarUrl.StartsWith("http"))
                        {
                            message.BotAvatarUrl = _urlHelper.BuildAvatarStorageUrl(_config.BaseUrl, message.BotAvatarUrl);
                        }

                        // Thêm đường dẫn đầy đủ cho ChatAttachment FileUrl
                        if (message.ChatAttachments != null && message.ChatAttachments.Count > 0)
                        {
                            foreach (var attachment in message.ChatAttachments)
                            {
                                if (!string.IsNullOrEmpty(attachment.FileUrl) && !attachment.FileUrl.StartsWith("http"))
                                {
                                    attachment.FileUrl = _urlHelper.BuildFileChatStorageUrl(_config.BaseUrl, attachment.FileUrl);
                                }
                            }
                        }
                    }
                }

                return chatMessages;
            }

            /// <summary>
            /// Xóa đoạn text từ [STAGE] đến [RESPONSE] trong message content
            /// </summary>
            /// <param name="content">Nội dung message gốc</param>
            /// <returns>Nội dung message đã được xử lý</returns>
            private string RemoveStageResponseText(string content)
            {
                if (string.IsNullOrEmpty(content))
                    return content;

                const string stageStart = "[STAGE]";
                const string responseEnd = "[RESPONSE]";

                var stageIndex = content.IndexOf(stageStart, StringComparison.OrdinalIgnoreCase);
                if (stageIndex == -1)
                    return content;

                var responseIndex = content.IndexOf(responseEnd, stageIndex, StringComparison.OrdinalIgnoreCase);
                if (responseIndex == -1)
                    return content;

                // Xóa từ [STAGE] đến hết [RESPONSE]
                var beforeStage = content.Substring(0, stageIndex);
                var afterResponse = content.Substring(responseIndex + responseEnd.Length);
                
                return beforeStage + afterResponse;
            }
        }
    }
} 