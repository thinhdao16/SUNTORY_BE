using AutoMapper;
using CoreV2.Application.Repositories;
using CoreV2.Application.Services;
using CoreV2.Domain.Constants;
using CoreV2.Domain.Models.Chat;
using CoreV2.Domain.Models.Common;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using CoreV2.Application.Helpers;

namespace CoreV2.Application.Features.ChatUser.Queries
{
    public class GetChatAttachmentsByChatCodeQuery : BasePaginationQuery, IRequest<Paged<List<ChatAttachmentModel>>>
    {
        public string ChatCode { get; set; } = null!;

        public class GetChatAttachmentsByChatCodeQueryHandler : IRequestHandler<GetChatAttachmentsByChatCodeQuery, Paged<List<ChatAttachmentModel>>>
        {
            private readonly IChatInfoRepository _chatInfoRepository;
            private readonly IChatParticipantRepository _chatParticipantRepository;
            private readonly IChatAttachmentRepository _chatAttachmentRepository;
            private readonly IChatMessageRepository _chatMessageRepository;
            private readonly IMapper _mapper;
            private readonly ILogger<GetChatAttachmentsByChatCodeQueryHandler> _logger;
            private readonly Config _config;
            private readonly UrlHelper _urlHelper;

            public GetChatAttachmentsByChatCodeQueryHandler(
                IChatInfoRepository chatInfoRepository,
                IChatParticipantRepository chatParticipantRepository,
                IChatAttachmentRepository chatAttachmentRepository,
                IChatMessageRepository chatMessageRepository,
                IMapper mapper,
                ILogger<GetChatAttachmentsByChatCodeQueryHandler> logger,
                IOptions<Config> config,
                UrlHelper urlHelper)
            {
                _chatInfoRepository = chatInfoRepository;
                _chatParticipantRepository = chatParticipantRepository;
                _chatAttachmentRepository = chatAttachmentRepository;
                _chatMessageRepository = chatMessageRepository;
                _mapper = mapper;
                _logger = logger;
                _config = config.Value;
                _urlHelper = urlHelper;
            }

            public async Task<Paged<List<ChatAttachmentModel>>> Handle(GetChatAttachmentsByChatCodeQuery request, CancellationToken cancellationToken)
            {
                try
                {
                    // 1. Kiểm tra ChatInfo có tồn tại không
                    var chatInfo = await _chatInfoRepository.GetOne(c => 
                        c.Code == request.ChatCode && 
                        c.DeleteDate == null,
                        cancellationToken: cancellationToken);

                    if (chatInfo == null)
                    {
                        _logger.LogWarning("ChatInfo with code {ChatCode} not found", request.ChatCode);
                        return null;
                    }

                    // 2. Kiểm tra user có quyền truy cập chat room không
                    var participant = await _chatParticipantRepository.GetOne(p => 
                        p.ChatInfoId == chatInfo.Id && 
                        p.UserId == request.UserId && 
                        p.Status == (int)AppEnums.NormalStatus.Active &&
                        p.DeleteDate == null,
                        cancellationToken: cancellationToken);

                    if (participant == null)
                    {
                        _logger.LogWarning("User {UserId} does not have access to chat room {ChatCode}", request.UserId, request.ChatCode);
                        return null;
                    }

                    // 3. Lấy tất cả chat attachments của room này với pagination
                    var paged = await _chatAttachmentRepository.GetPagination(
                        filter: ca => ca.ChatMessage.ChatInfoId == chatInfo.Id &&
                                     ca.DeleteDate == null,
                        orderBy: ca => ca.OrderByDescending(c => c.CreateDate),
                        pageNumber: request.PageNumber,
                        pageSize: request.PageSize,
                        includes: q => q.Include(ca => ca.ChatMessage)
                                       .Include(ca => ca.CreateUserNavigation)
                    );

                    var attachments = paged.ProjectToList<Domain.Entities.ChatAttachment, ChatAttachmentModel>(_mapper.ConfigurationProvider);

                    if (!attachments.Data.Any())
                    {
                        _logger.LogInformation("No attachments found for chat room {ChatCode}", request.ChatCode);
                        return attachments;
                    }

                    // 4. Xử lý URLs cho attachments
                    foreach (var attachment in attachments.Data)
                    {
                        if (!string.IsNullOrEmpty(attachment.FileName))
                        {
                            attachment.FileUrl = _urlHelper.BuildFileChatStorageUrl(_config.BaseUrl, attachment.FileName);
                        }
                    }

                    _logger.LogInformation("Retrieved {Count} attachments for chat room {ChatCode} for user {UserId}", 
                        attachments.Data.Count, request.ChatCode, request.UserId);

                    return attachments;
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Error getting chat attachments for room {ChatCode} and user {UserId}", 
                        request.ChatCode, request.UserId);
                    return null;
                }
            }
        }
    }
} 