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
using Microsoft.Extensions.Logging;
using Microsoft.EntityFrameworkCore;
using Newtonsoft.Json;
using CoreV2.Application.Features.Account.Queries;

namespace CoreV2.Application.Features.ChatUser.Commands
{
    public class LeaveGroupChatCommand : BaseFields, IRequest<LeaveGroupChatResponseModel?>
    {
        [Required]
        public string ChatCode { get; set; } = null!;
        
        /// <summary>
        /// UserId của user sẽ được chuyển quyền admin (chỉ áp dụng khi người rời là admin)
        /// Nếu null, sẽ chuyển quyền cho user có thâm niên lâu nhất
        /// </summary>
        public ulong? NewAdminUserId { get; set; }
    }

    public class LeaveGroupChatResponseModel
    {
        public ulong ChatInfoId { get; set; }
        public string ChatCode { get; set; } = null!;
        public string Title { get; set; } = null!;
        public bool IsSuccess { get; set; }
        public string Message { get; set; } = null!;
    }

    public class LeaveGroupChatCommandHandler : BaseFields, IRequestHandler<LeaveGroupChatCommand, LeaveGroupChatResponseModel?>
    {
        private readonly IChatParticipantRepository _chatParticipantRepository;
        private readonly IChatInfoRepository _chatInfoRepository;
        private readonly IUnitOfWork _unitOfWork;
        private readonly IMapper _mapper;
        private readonly IChatNotificationService _chatNotificationService;
        private readonly IRedisRoomChatService _redisRoomChatService;
        private readonly ILogger<LeaveGroupChatCommandHandler> _logger;
        private readonly IMediator _mediator;

        public LeaveGroupChatCommandHandler(
            IChatParticipantRepository chatParticipantRepository,
            IChatInfoRepository chatInfoRepository,
            IUnitOfWork unitOfWork,
            IMapper mapper,
            IChatNotificationService chatNotificationService,
            IRedisRoomChatService redisRoomChatService,
            ILogger<LeaveGroupChatCommandHandler> logger,
            IMediator mediator)
        {
            _chatParticipantRepository = chatParticipantRepository;
            _chatInfoRepository = chatInfoRepository;
            _unitOfWork = unitOfWork;
            _mapper = mapper;
            _chatNotificationService = chatNotificationService;
            _redisRoomChatService = redisRoomChatService;
            _logger = logger;
            _mediator = mediator;
        }

        public async Task<LeaveGroupChatResponseModel?> Handle(LeaveGroupChatCommand request, CancellationToken cancellationToken)
        {
            try
            {
                // 1. Kiểm tra ChatInfo có tồn tại không
                var chatInfo = await _chatInfoRepository.GetOne(c => c.Code == request.ChatCode && c.DeleteDate == null, cancellationToken: cancellationToken);
                if (chatInfo == null)
                {
                    throw new Exception("Chat room not found");
                }

                // 2. Kiểm tra user có tham gia nhóm chat không
                var currentParticipant = await _chatParticipantRepository.GetOne(
                    cp => cp.ChatInfoId == chatInfo.Id
                          && cp.UserId == request.UserId
                          && cp.Status == Convert.ToInt32(AppEnums.NormalStatus.Active)
                          && cp.DeleteDate == null,
                    cancellationToken: cancellationToken);

                if (currentParticipant == null)
                {
                    throw new Exception("You are not a member of this chat room");
                }

                // 3. Kiểm tra xem user có phải là admin không
                bool isAdmin = currentParticipant.IsAdmin == 1;
                ulong? newAdminUserId = null;

                // 4. Set status của current participant thành Remove
                currentParticipant.Status = Convert.ToInt32(AppEnums.NormalStatus.Remove);
                currentParticipant.UpdateDate = DateTime.Now;
                currentParticipant.UpdateUser = request.UserId;

                // 5. Nếu user là admin, chuyển quyền admin cho user được chọn hoặc user gia nhập lâu nhất
                if (isAdmin)
                {
                    ChatParticipant? nextAdmin = null;

                    // Ưu tiên chuyển quyền cho user được chọn (nếu có)
                    if (request.NewAdminUserId.HasValue)
                    {
                        nextAdmin = await _chatParticipantRepository.GetOne(
                            cp => cp.ChatInfoId == chatInfo.Id
                                  && cp.UserId == request.NewAdminUserId.Value
                                  && cp.UserId != request.UserId
                                  && cp.Status == Convert.ToInt32(AppEnums.NormalStatus.Active)
                                  && cp.DeleteDate == null,
                            cancellationToken: cancellationToken);

                        if (nextAdmin == null)
                        {
                            _logger.LogWarning($"User {request.NewAdminUserId.Value} not found");
                        }
                    }

                    // Nếu không có user được chọn hoặc user được chọn không hợp lệ, tìm user gia nhập lâu nhất
                    if (nextAdmin == null)
                    {
                        nextAdmin = await _chatParticipantRepository.Get(
                            cp => cp.ChatInfoId == chatInfo.Id
                                  && cp.UserId != request.UserId
                                  && cp.Status == Convert.ToInt32(AppEnums.NormalStatus.Active)
                                  && cp.DeleteDate == null)
                            .OrderBy(cp => cp.CreateDate)
                            .FirstOrDefaultAsync(cancellationToken);
                    }

                    if (nextAdmin != null)
                    {
                        // Chuyển quyền admin cho user đã chọn
                        nextAdmin.IsAdmin = 1;
                        nextAdmin.UpdateDate = DateTime.Now;
                        nextAdmin.UpdateUser = request.UserId;
                        newAdminUserId = nextAdmin.UserId;

                        // User hiện tại mất quyền admin
                        currentParticipant.IsAdmin = 0;
                        currentParticipant.UpdateDate = DateTime.Now;
                        currentParticipant.UpdateUser = request.UserId;

                        _logger.LogInformation($"Successfully transferred admin rights from user {request.UserId} to user {newAdminUserId} in group {chatInfo.Code}");
                    }
                    else
                    {
                        _logger.LogWarning($"No valid user found to transfer admin rights in group {chatInfo.Code}");
                    }
                }

                await _unitOfWork.SaveChangesAsync(cancellationToken);

                // 6. Gửi tin nhắn thông báo user rời group và chuyển quyền admin (nếu có)
                try
                {
                    if (isAdmin)
                    {
                        // Gửi tin nhắn thông báo admin rời group
                        var getActorQuery = new GetUserBasicInfoQuery { UserId = request.UserId };
                        var actor = await _mediator.Send(getActorQuery, cancellationToken);

                        var eventChatModel = new EventChatModel
                        {
                            Event = GroupMessageType.NOTIFY_GROUP_CHAT_ADMIN_LEAVE_GROUP.ToString(),
                            UserIds = new List<ulong>(),
                            ActorId = request.UserId,
                            Users = new List<UserBasicInfoModel>(),
                            Actor = actor
                        };
                        var leaveMessageCommand = new SendMessageToChatRoomCommand
                        {
                            ChatCode = chatInfo.Code,
                            MessageText = JsonConvert.SerializeObject(eventChatModel),
                            UserId = request.UserId,
                            Files = null,
                            ReplyToMessageCode = null,
                            TempId = null
                        };

                        await _mediator.Send(leaveMessageCommand, cancellationToken);
                        _logger.LogInformation($"Sent leave message to group {chatInfo.Code} for user {request.UserId}");
                    }
                    else
                    {
                        // Gửi tin nhắn thông báo user rời group
                        var getActorQuery = new GetUserBasicInfoQuery { UserId = request.UserId };
                        var actor = await _mediator.Send(getActorQuery, cancellationToken);

                        var eventChatModel = new EventChatModel
                        {
                            Event = GroupMessageType.NOTIFY_GROUP_CHAT_USER_LEAVE_GROUP.ToString(),
                            UserIds = new List<ulong>(),
                            ActorId = request.UserId,
                            Users = new List<UserBasicInfoModel>(),
                            Actor = actor
                        };
                        var leaveMessageCommand = new SendMessageToChatRoomCommand
                        {
                            ChatCode = chatInfo.Code,
                            MessageText = JsonConvert.SerializeObject(eventChatModel),
                            UserId = request.UserId,
                            Files = null,
                            ReplyToMessageCode = null,
                            TempId = null
                        };

                        await _mediator.Send(leaveMessageCommand, cancellationToken);
                        _logger.LogInformation($"Sent leave message to group {chatInfo.Code} for user {request.UserId}");
                    }



                    // Gửi tin nhắn thông báo chuyển quyền admin (nếu có admin mới)
                    if (newAdminUserId.HasValue)
                    {
                        var getNewAdminQuery = new GetUsersBasicInfoQuery { UserIds = new List<ulong> { newAdminUserId.Value } };
                        var newAdmins = await _mediator.Send(getNewAdminQuery, cancellationToken);

                        var getActorQuery = new GetUserBasicInfoQuery { UserId = request.UserId };
                        var actor = await _mediator.Send(getActorQuery, cancellationToken);

                        var eventChatModel = new EventChatModel
                        {
                            Event = GroupMessageType.NOTIFY_GROUP_CHAT_CHANGE_ADMIN.ToString(),
                            UserIds = new List<ulong> { newAdminUserId.Value },
                            ActorId = request.UserId,
                            Users = newAdmins,
                            Actor = actor
                        };
                        var transferAdminMessageCommand = new SendMessageToChatRoomCommand
                        {
                            ChatCode = chatInfo.Code,
                            MessageText = JsonConvert.SerializeObject(eventChatModel),
                            UserId = request.UserId,
                            Files = null,
                            ReplyToMessageCode = null,
                            TempId = null
                        };

                        await _mediator.Send(transferAdminMessageCommand, cancellationToken);
                        _logger.LogInformation($"Sent admin transfer message to group {chatInfo.Code} for new admin {newAdminUserId.Value}");
                    }
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, $"Error sending leave group messages to group {chatInfo.Code}: {ex.Message}");
                }

                // 7. Xóa room chat khỏi Redis của user
                try
                {
                    await _redisRoomChatService.RemoveRoomChatFromUserAsync(request.UserId, request.ChatCode, cancellationToken);
                    _logger.LogInformation($"Removed room chat {request.ChatCode} from Redis for user {request.UserId}");
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Error removing room chat from Redis for user {UserId} in chat {ChatCode}", request.UserId, request.ChatCode);
                }

                // 8. Gửi thông báo cho các thành viên khác
                try
                {
                    await _chatNotificationService.NotifyUserLeftGroupChatAsync(chatInfo.Code, request.UserId, chatInfo.Id, isAdmin, cancellationToken);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Error sending notification for user leaving group chat");
                }

                // 9. Xóa user khỏi group chat để không cho họ xem tin nhắn nữa
                try
                {
                    await _chatNotificationService.RemoveUserFromChatRoomAsync(request.UserId, chatInfo.Code, cancellationToken);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Error removing user from chat room");
                }

                return new LeaveGroupChatResponseModel
                {
                    ChatInfoId = chatInfo.Id,
                    ChatCode = chatInfo.Code,
                    Title = chatInfo.Title,
                    IsSuccess = true,
                    Message = "Successfully left the group chat"
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error leaving group chat for user {UserId} in chat {ChatCode}", request.UserId, request.ChatCode);
                throw;
            }
        }
    }
}