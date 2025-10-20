using AutoMapper;
using CoreV2.Application.Helpers;
using CoreV2.Application.Repositories;
using CoreV2.Application.Repositories.Base;
using CoreV2.Application.Services;
using CoreV2.Domain.Constants;
using CoreV2.Domain.Entities;
using CoreV2.Domain.Models.Common;
using CoreV2.Domain.Models.User;
using MediatR;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using System.ComponentModel.DataAnnotations;

namespace CoreV2.Application.Features.Friendship.Commands
{
    public class SendFriendRequestCommand : BaseFields, IRequest<Response<FriendRequestListModel>>
    {
        [Required]
        public required ulong ToUserId { get; set; }
        
        public string? InviteMessage { get; set; }

        public class SendFriendRequestCommandHandler : IRequestHandler<SendFriendRequestCommand, Response<FriendRequestListModel>>
        {
            private readonly IFriendRequestRepository _friendRequestRepository;
            private readonly IFriendshipHistoryRepository _friendshipHistoryRepository;
            private readonly IFriendshipRepository _friendshipRepository;
            private readonly IUserRepository _userRepository;
            private readonly IUnitOfWork _unitOfWork;
            private readonly IMapper _mapper;
            private readonly IChatNotificationService _chatNotificationService;
            private readonly IChatFirebaseNotificationService _chatFirebaseNotificationService;
            private readonly INotificationCountService _notificationCountService;
            private readonly ILogger<SendFriendRequestCommandHandler> _logger;
            public SendFriendRequestCommandHandler(
                IFriendRequestRepository friendRequestRepository,
                IFriendshipHistoryRepository friendshipHistoryRepository,
                IFriendshipRepository friendshipRepository,
                IUserRepository userRepository,
                IUnitOfWork unitOfWork,
                IMapper mapper,
                IChatNotificationService chatNotificationService,
                IChatFirebaseNotificationService chatFirebaseNotificationService,
                INotificationCountService notificationCountService,
                ILogger<SendFriendRequestCommandHandler> logger)
            {
                _friendRequestRepository = friendRequestRepository;
                _friendshipHistoryRepository = friendshipHistoryRepository;
                _friendshipRepository = friendshipRepository;
                _userRepository = userRepository;
                _unitOfWork = unitOfWork;
                _mapper = mapper;
                _chatNotificationService = chatNotificationService;
                _chatFirebaseNotificationService = chatFirebaseNotificationService;
                _notificationCountService = notificationCountService;
                _logger = logger;
            }

            public async Task<Response<FriendRequestListModel>> Handle(SendFriendRequestCommand command, CancellationToken cancellationToken)
            {
                if (command.UserId == command.ToUserId)
                {
                    throw new BadHttpRequestException("Cannot send friend request to yourself");
                }

                var dateNow = UtilsHelper.DateNow();

                // Kiểm tra user đích có tồn tại không
                var toUser = await _userRepository.GetOne(u => u.Id == command.ToUserId && u.Status == (int)AppEnums.UserStatus.Active);
                if (toUser == null)
                {
                    throw new BadHttpRequestException("Target user not found or inactive");
                }

                // Kiểm tra đã là bạn bè chưa
                var existingFriendship = await _friendshipRepository.GetOne(f => 
                    ((f.UserId == command.UserId && f.FriendId == command.ToUserId) ||
                     (f.UserId == command.ToUserId && f.FriendId == command.UserId)) &&
                    f.Status == (int)AppEnums.NormalStatus.Active);

                if (existingFriendship != null)
                {
                    throw new BadHttpRequestException("You are already friends with this user");
                }

                // Kiểm tra đã có friend request pending chưa (cả 2 chiều)
                var existingRequest = await _friendRequestRepository.GetOne(fr => 
                    ((fr.FromUserId == command.UserId && fr.ToUserId == command.ToUserId) ||
                     (fr.FromUserId == command.ToUserId && fr.ToUserId == command.UserId)) &&
                    fr.InviteStatus == (int)AppEnums.InviteStatusType.PENDING &&
                    fr.Status == (int)AppEnums.NormalStatus.Active);

                if (existingRequest != null)
                {
                    if (existingRequest.FromUserId == command.ToUserId)
                    {
                        throw new BadHttpRequestException("This user has already sent you a friend request");
                    }
                    else
                    {
                        throw new BadHttpRequestException("Friend request already exists");
                    }
                }

                // Lấy thông tin user hiện tại (người gửi request)
                var fromUser = await _userRepository.GetOne(u => u.Id == command.UserId);

                // Tạo friend request
                var friendRequest = new FriendRequest
                {
                    Code = Guid.NewGuid().ToString(),
                    FromUserId = command.UserId,
                    ToUserId = command.ToUserId,
                    InviteStatus = (int)AppEnums.InviteStatusType.PENDING,
                    InviteMessage = command.InviteMessage,
                    InviteType = (int)AppEnums.InviteType.Normal,
                    Status = (int)AppEnums.NormalStatus.Active,
                    CreateDate = dateNow,
                    CreateUser = command.UserId,
                    FromUser = fromUser,
                    ToUser = toUser
                };

                _friendRequestRepository.Add(friendRequest);

                // Tạo friendship history
                var friendshipHistory = new FriendshipHistory
                {
                    UserId = command.UserId,
                    FriendId = command.ToUserId,
                    Action = (int)AppEnums.FriendshipHistoryStatus.SentRequest,
                    Status = (int)AppEnums.NormalStatus.Active,
                    CreateDate = dateNow,
                    CreateUser = command.UserId
                };

                _friendshipHistoryRepository.Add(friendshipHistory);

                await _unitOfWork.SaveChangesAsync(cancellationToken);

                // Gửi thông báo đến user nhận lời mời
                try
                {
                    await _chatNotificationService.NotifyFriendRequestSentAsync(
                        command.UserId,
                        command.ToUserId,
                        command.InviteMessage ?? "",
                        friendRequest.Code,
                        cancellationToken);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Error sending friend request sent notification");
                }

                // Gửi notification cho người gửi request
                await _chatNotificationService.SendNotificationToUserAsync(
                    command.UserId, 
                    "FriendRequestEvent", 
                    new
                    {
                        Event = "FriendRequestSent",
                        Message = $"You have sent a friend request to user ID: {command.ToUserId}",
                        FriendInfo = new
                        {
                            UserId = command.ToUserId,
                            UserName = toUser?.FullName ?? toUser?.UserName
                        },
                        Timestamp = dateNow
                    }, 
                    cancellationToken);

                // Gửi notification cho người nhận request
                await _chatNotificationService.SendNotificationToUserAsync(
                    command.ToUserId, 
                    "FriendRequestEvent", 
                    new
                    {
                        Event = "FriendRequestSent",
                        Message = $"You have received a friend request from user ID: {command.UserId}",
                        FriendInfo = new
                        {
                            UserId = command.UserId,
                            UserName = fromUser?.FullName ?? fromUser?.UserName
                        },
                        Timestamp = dateNow
                    }, 
                    cancellationToken);

                // Gửi Firebase notification cho người nhận friend request
                try
                {
                    var fromUserName = $"{fromUser?.Firstname} {fromUser?.Lastname}".Trim();
                    if (string.IsNullOrEmpty(fromUserName))
                    {
                        fromUserName = fromUser?.UserName ?? "Someone";
                    }

                    await _chatFirebaseNotificationService.SendFriendRequestNotificationAsync(
                        command.UserId,
                        fromUserName,
                        command.ToUserId,
                        command.InviteMessage,
                        friendRequest.Code,
                        cancellationToken);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, $"Error sending Firebase friend request notification from user {command.UserId} to user {command.ToUserId}");
                }

                // Gửi notification counts cho cả 2 users
                try
                {
                    await _notificationCountService.SendNotificationCountsToUsersAsync(
                        new[] { command.UserId, command.ToUserId }, 
                        cancellationToken);
                    
                    _logger.LogInformation($"Sent notification counts to users {command.UserId} and {command.ToUserId} after friend request");
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, $"Error sending notification counts after friend request from {command.UserId} to {command.ToUserId}");
                }

                // Map friend request sang FriendRequestListModel
                var friendRequestModel = _mapper.Map<FriendRequestListModel>(friendRequest);

                return new Response<FriendRequestListModel>(AppEnums.ResponseResult.SUCCESS)
                {
                    Message = "Friend request sent successfully",
                    Data = friendRequestModel
                };
            }
        }
    }
} 