using AutoMapper;
using CoreV2.Application.Repositories;
using CoreV2.Application.Repositories.Base;
using CoreV2.Application.Services;
using CoreV2.Domain.Entities;
using CoreV2.Domain.Models.Chat;
using CoreV2.Domain.Models.Common;
using CoreV2.Domain.Constants;
using static CoreV2.Domain.Constants.AppEnums;
using MediatR;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using Microsoft.Extensions.Logging;
using Microsoft.EntityFrameworkCore;

namespace CoreV2.Application.Features.ChatUser.Commands
{
    public class UpdateChatParticipantQuietStatusCommand : BaseFields, IRequest<UpdateChatParticipantQuietStatusResponseModel?>
    {
        [Required]
        public string ChatCode { get; set; } = null!;

        [Required]
        public bool IsQuiet { get; set; }
    }

    public class UpdateChatParticipantQuietStatusResponseModel
    {
        public string ChatCode { get; set; } = null!;
        public ulong UserId { get; set; }
        public bool IsQuiet { get; set; }
        public string Message { get; set; } = null!;
    }

    public class UpdateChatParticipantQuietStatusCommandHandler : IRequestHandler<UpdateChatParticipantQuietStatusCommand, UpdateChatParticipantQuietStatusResponseModel?>
    {
        private readonly IChatParticipantRepository _chatParticipantRepository;
        private readonly IChatInfoRepository _chatInfoRepository;
        private readonly IRedisRoomChatService _redisRoomChatService;
        private readonly IUnitOfWork _unitOfWork;
        private readonly ILogger<UpdateChatParticipantQuietStatusCommandHandler> _logger;

        public UpdateChatParticipantQuietStatusCommandHandler(
            IChatParticipantRepository chatParticipantRepository,
            IChatInfoRepository chatInfoRepository,
            IRedisRoomChatService redisRoomChatService,
            IUnitOfWork unitOfWork,
            ILogger<UpdateChatParticipantQuietStatusCommandHandler> logger)
        {
            _chatParticipantRepository = chatParticipantRepository;
            _chatInfoRepository = chatInfoRepository;
            _redisRoomChatService = redisRoomChatService;
            _unitOfWork = unitOfWork;
            _logger = logger;
        }

        public async Task<UpdateChatParticipantQuietStatusResponseModel?> Handle(UpdateChatParticipantQuietStatusCommand request, CancellationToken cancellationToken)
        {
            try
            {
                // 1. Kiểm tra ChatInfo tồn tại và không bị xóa
                var chatInfo = await _chatInfoRepository.GetOne(
                    c => c.Code == request.ChatCode && c.DeleteDate == null,
                    cancellationToken: cancellationToken);

                if (chatInfo == null)
                {
                    throw new Exception("Chat room not found");
                }

                // 2. Tìm ChatParticipant của user hiện tại
                var userParticipant = await _chatParticipantRepository.GetOne(
                    p => p.ChatInfo.Code == request.ChatCode &&
                         p.UserId == request.UserId &&
                         p.Status == Convert.ToInt32(NormalStatus.Active) &&
                         p.DeleteDate == null,
                    cancellationToken: cancellationToken);

                if (userParticipant == null)
                {
                    throw new Exception("You are not a participant in this chat room");
                }

                // 3. Kiểm tra quyền: chỉ user đó mới có thể thay đổi trạng thái IsQuiet của chính mình
                if (userParticipant.UserId != request.UserId)
                {
                    throw new Exception("You can only change your own quiet status");
                }

                // 4. Cập nhật trạng thái IsQuiet
                userParticipant.IsQuiet = (sbyte)(request.IsQuiet ? 1 : 0);
                userParticipant.UpdateDate = DateTime.UtcNow;
                userParticipant.UpdateUser = request.UserId;

                // 5. Lưu thay đổi vào database
                await _unitOfWork.SaveChangesAsync(cancellationToken);

                _logger.LogInformation($"Updated IsQuiet status for user {request.UserId} in chat {request.ChatCode} to {request.IsQuiet}");

                // 6. Cập nhật IsQuiet trong Redis cache cho user room chats
                await UpdateUserRoomChatQuietStatusInRedisAsync(request.UserId, request.ChatCode, request.IsQuiet, cancellationToken);

                var statusMessage = request.IsQuiet
                    ? "You have turned on quiet mode for this chat"
                    : "You have turned off quiet mode for this chat";

                return new UpdateChatParticipantQuietStatusResponseModel
                {
                    ChatCode = request.ChatCode,
                    UserId = request.UserId,
                    IsQuiet = request.IsQuiet,
                    Message = statusMessage
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error updating IsQuiet status for user {request.UserId} in chat {request.ChatCode}");
                throw;
            }
        }

        /// <summary>
        /// Cập nhật IsQuiet status cho room chat trong Redis cache của user
        /// </summary>
        private async Task UpdateUserRoomChatQuietStatusInRedisAsync(ulong userId, string chatCode, bool isQuiet, CancellationToken cancellationToken)
        {
            try
            {
                // Lấy danh sách room chats của user từ Redis
                var userRoomChats = await _redisRoomChatService.GetUserRoomChatsAsync(userId, cancellationToken);
                
                if (userRoomChats.Any())
                {
                    // Tìm room chat với ChatCode tương ứng
                    var targetRoomChat = userRoomChats.FirstOrDefault(r => r.Code == chatCode);
                    
                    if (targetRoomChat != null)
                    {
                        // Cập nhật IsQuiet status
                        targetRoomChat.IsQuiet = isQuiet;
                        
                        // Lưu lại danh sách đã cập nhật vào Redis
                        await _redisRoomChatService.UpdateUserRoomChatsAsync(userId, userRoomChats, cancellationToken);
                        
                        _logger.LogInformation($"Updated IsQuiet status in Redis cache for user {userId} in chat {chatCode} to {isQuiet}");
                    }
                    else
                    {
                        _logger.LogWarning($"Room chat {chatCode} not found in Redis cache for user {userId}");
                    }
                }
                else
                {
                    _logger.LogInformation($"No room chats found in Redis cache for user {userId}");
                }
            }
            catch (Exception ex)
            {
                // Log lỗi nhưng không throw để không ảnh hưởng đến response chính
                _logger.LogError(ex, $"Error updating IsQuiet status in Redis cache for user {userId} in chat {chatCode}");
            }
        }
    }
} 