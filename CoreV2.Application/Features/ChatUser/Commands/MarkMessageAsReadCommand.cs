using MediatR;
using CoreV2.Application.Repositories;
using CoreV2.Application.Repositories.Base;
using CoreV2.Application.Services;
using CoreV2.Domain.Models.Common;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace CoreV2.Application.Features.ChatUser.Commands
{
    public class MarkMessageAsReadCommand : BaseFields, IRequest<bool>
    {
        public string ChatCode { get; set; } = null!;
        public string MessageCode { get; set; } = null!;

        public class Handler : IRequestHandler<MarkMessageAsReadCommand, bool>
        {
            private readonly IChatInfoRepository _chatInfoRepository;
            private readonly IChatParticipantRepository _chatParticipantRepository;
            private readonly IChatMessageRepository _chatMessageRepository;
            private readonly IChatSyncService _chatSyncService;
            private readonly IUnitOfWork _unitOfWork;
            private readonly ILogger<Handler> _logger;

            public Handler(
                IChatInfoRepository chatInfoRepository,
                IChatParticipantRepository chatParticipantRepository,
                IChatMessageRepository chatMessageRepository,
                IChatSyncService chatSyncService,
                IUnitOfWork unitOfWork,
                ILogger<Handler> logger)
            {
                _chatInfoRepository = chatInfoRepository;
                _chatParticipantRepository = chatParticipantRepository;
                _chatMessageRepository = chatMessageRepository;
                _chatSyncService = chatSyncService;
                _unitOfWork = unitOfWork;
                _logger = logger;
            }

            public async Task<bool> Handle(MarkMessageAsReadCommand request, CancellationToken cancellationToken)
            {
                try
                {
                    // Tìm ChatInfo theo Code
                    var chatInfo = await _chatInfoRepository.Get(
                        filter: ci => ci.Code == request.ChatCode && ci.DeleteDate == null)
                        .FirstOrDefaultAsync(cancellationToken);

                    if (chatInfo == null)
                    {
                        _logger.LogWarning($"Chat room {request.ChatCode} not found");
                        return false;
                    }

                    // Tìm ChatMessage theo MessageCode
                    var chatMessage = await _chatMessageRepository.Get(
                        filter: cm => cm.Code == request.MessageCode 
                                     && cm.ChatInfoId == chatInfo.Id 
                                     && cm.DeleteDate == null)
                        .FirstOrDefaultAsync(cancellationToken);

                    if (chatMessage == null)
                    {
                        _logger.LogWarning($"Message {request.MessageCode} not found in chat {request.ChatCode}");
                        return false;
                    }

                    // Kiểm tra quyền của User thông qua ChatParticipant
                    var participant = await _chatParticipantRepository.Get(
                        filter: cp => cp.ChatInfoId == chatInfo.Id 
                                     && cp.UserId == request.UserId 
                                     && cp.DeleteDate == null)
                        .FirstOrDefaultAsync(cancellationToken);

                    if (participant == null)
                    {
                        _logger.LogWarning($"User {request.UserId} does not have access to chat {request.ChatCode}");
                        return false;
                    }

                    // Cập nhật LastReadMessageId nếu message này mới hơn message đã đọc gần đây nhất
                    if (participant.LastReadMessageId == null || chatMessage.Id > participant.LastReadMessageId)
                    {
                        participant.LastReadMessageId = chatMessage.Id;
                        participant.UpdateDate = DateTime.UtcNow;
                        participant.UpdateUser = request.UserId;

                        _chatParticipantRepository.Update(participant);
                        await _unitOfWork.SaveChangesAsync(cancellationToken);

                        // Đồng bộ với Redis (reset unread count và update last read message)
                        await _chatSyncService.SyncRoomChatOnMessageReadAsync(
                            request.UserId, 
                            request.ChatCode, 
                            chatMessage.Id, 
                            cancellationToken);

                        _logger.LogInformation($"Updated last read message for user {request.UserId} in chat {request.ChatCode} to message {chatMessage.Id} (Code: {request.MessageCode})");
                    }

                    return true;
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, $"Error marking message as read for user {request.UserId} in chat {request.ChatCode} with message code {request.MessageCode}");
                    return false;
                }
            }
        }
    }
} 