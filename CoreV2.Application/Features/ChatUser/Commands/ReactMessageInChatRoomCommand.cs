using MediatR;
using CoreV2.Domain.Entities;
using CoreV2.Application.Repositories;
using System.Threading;
using System.Threading.Tasks;
using System;
using CoreV2.Application.Repositories.Base;
using AutoMapper;
using CoreV2.Application.Services;
using CoreV2.Domain.Models.Chat;
using CoreV2.Domain.Models.Common;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using CoreV2.Domain.Constants;
using CoreV2.Application.Helpers;

namespace CoreV2.Application.Features.ChatUser.Commands
{
    public class ReactMessageInChatRoomCommand : BaseFields, IRequest<bool>
    {
        public string MessageCode { get; set; } = null!;
        public ulong ReactionTypeId { get; set; }

        public class Handler : IRequestHandler<ReactMessageInChatRoomCommand, bool>
        {
            private readonly IChatMessageRepository _chatMessageRepository;
            private readonly IChatMessageReactionRepository _chatMessageReactionRepository;
            private readonly IUnitOfWork _unitOfWork;
            private readonly IMapper _mapper;
            private readonly IChatNotificationService _chatNotificationService;
            private readonly IRedisChatService _redisChatService;
            private readonly ILogger<Handler> _logger;
            private readonly Config _config;
            private readonly UrlHelper _urlHelper;

            public Handler(
                IChatMessageRepository chatMessageRepository,
                IChatMessageReactionRepository chatMessageReactionRepository,
                IUnitOfWork unitOfWork,
                IMapper mapper,
                IChatNotificationService chatNotificationService,
                IRedisChatService redisChatService,
                ILogger<Handler> logger,
                IOptions<Config> config,
                UrlHelper urlHelper)
            {
                _chatMessageRepository = chatMessageRepository;
                _chatMessageReactionRepository = chatMessageReactionRepository;
                _unitOfWork = unitOfWork;
                _mapper = mapper;
                _chatNotificationService = chatNotificationService;
                _redisChatService = redisChatService;
                _logger = logger;
                _config = config.Value;
                _urlHelper = urlHelper;
            }

            public async Task<bool> Handle(ReactMessageInChatRoomCommand request, CancellationToken cancellationToken)
            {
                // Lấy message theo code
                var message = await _chatMessageRepository.GetOne(
                    x => x.Code == request.MessageCode && x.DeleteDate == null,
                    includes: null);
                if (message == null)
                    return false;

                // Kiểm tra đã có reaction của user này cho message này chưa
                var reaction = await _chatMessageReactionRepository.GetOne(
                    x => x.ChatMessageId == message.Id && x.UserId == request.UserId && x.DeleteDate == null,
                    includes: null,
                    cancellationToken: cancellationToken);

                if (reaction != null)
                {
                    // Nếu đã có, cập nhật ReactionTypeId
                    reaction.ReactionTypeId = request.ReactionTypeId;
                    reaction.UpdateDate = DateTime.UtcNow;
                    reaction.UpdateUser = request.UserId;
                    _chatMessageReactionRepository.Update(reaction);
                }
                else
                {
                    // Nếu chưa có, tạo mới
                    var newReaction = new ChatMessageReaction
                    {
                        ChatMessageId = message.Id,
                        UserId = request.UserId,
                        ReactionTypeId = request.ReactionTypeId,
                        Status = 1,
                        CreateDate = DateTime.UtcNow,
                        CreateUser = request.UserId
                    };
                    _chatMessageReactionRepository.Add(newReaction);
                }
                await _unitOfWork.SaveChangesAsync(cancellationToken);

                // Lấy lại message đã cập nhật để gửi notification và cập nhật Redis
                var messageFromDb = await _chatMessageRepository.GetOne(m =>
                    m.Id == message.Id,
                    includes: query => query.Include(cm => cm.User)
                                           .Include(cm => cm.ChatInfo)
                                           .Include(cm => cm.ChatAttachments.Where(ca => ca.DeleteDate == null))
                                           .Include(cm => cm.ChatMessageReactions)
                                               .ThenInclude(r => r.ReactionType)
                                           .Include(cm => cm.ChatMessageReactions)
                                               .ThenInclude(r => r.User),
                    cancellationToken: cancellationToken);
                if (messageFromDb != null)
                {
                    var messageModel = _mapper.Map<ChatMessageListModel>(messageFromDb);
                    if (!string.IsNullOrEmpty(messageModel.UserAvatar) && !messageModel.UserAvatar.StartsWith("http"))
                    {
                        messageModel.UserAvatar = _urlHelper.BuildAvatarStorageUrl(_config.BaseUrl, messageModel.UserAvatar);
                    }
                    if (messageModel.ChatAttachments != null && messageModel.ChatAttachments.Count > 0)
                    {
                        foreach (var attachment in messageModel.ChatAttachments)
                        {
                            if (!string.IsNullOrEmpty(attachment.FileUrl) && !attachment.FileUrl.StartsWith("http"))
                            {
                                attachment.FileUrl = _urlHelper.BuildFileChatStorageUrl(_config.BaseUrl, attachment.FileUrl);
                            }
                        }
                    }

                    // Cập nhật message trong Redis với reaction mới
                    if (!string.IsNullOrEmpty(messageModel.ChatInfo?.Code))
                    {
                        try
                        {
                            await _redisChatService.UpdateMessageAsync(messageModel.ChatInfo.Code, messageModel, cancellationToken);
                            _logger.LogInformation($"Updated message {messageModel.Id} with reaction in Redis for chat {messageModel.ChatInfo.Code}");
                        }
                        catch (Exception ex)
                        {
                            _logger.LogError(ex, $"Error updating message {messageModel.Id} with reaction in Redis for chat {messageModel.ChatInfo.Code}");
                        }
                    }

                    // Gửi notification react message
                    await _chatNotificationService.ReactUserMessageInChatRoomAsync(messageModel.ChatInfo?.Code, messageModel, cancellationToken);
                }
                return true;
            }
        }
    }
} 