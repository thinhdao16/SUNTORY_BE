using AutoMapper;
using CoreV2.Application.Helpers;
using CoreV2.Application.Repositories;
using CoreV2.Application.Repositories.Base;
using CoreV2.Application.Services;
using CoreV2.Domain.Constants;
using CoreV2.Domain.Entities;
using CoreV2.Domain.Models.Common;
using MediatR;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using System.ComponentModel.DataAnnotations;

namespace CoreV2.Application.Features.Friendship.Commands
{
    public class RejectFriendRequestCommand : BaseFields, IRequest<Response<string>>
    {
        [Required]
        public required ulong FriendRequestId { get; set; }

        public class RejectFriendRequestCommandHandler : IRequestHandler<RejectFriendRequestCommand, Response<string>>
        {
            private readonly IFriendRequestRepository _friendRequestRepository;
            private readonly IFriendshipHistoryRepository _friendshipHistoryRepository;
            private readonly IUnitOfWork _unitOfWork;
            private readonly IMapper _mapper;
            private readonly IChatNotificationService _chatNotificationService;
            private readonly INotificationCountService _notificationCountService;
            private readonly ILogger<RejectFriendRequestCommandHandler> _logger;
            public RejectFriendRequestCommandHandler(
                IFriendRequestRepository friendRequestRepository,
                IFriendshipHistoryRepository friendshipHistoryRepository,
                IUnitOfWork unitOfWork,
                IMapper mapper,
                IChatNotificationService chatNotificationService,
                INotificationCountService notificationCountService,
                ILogger<RejectFriendRequestCommandHandler> logger)
            {
                _friendRequestRepository = friendRequestRepository;
                _friendshipHistoryRepository = friendshipHistoryRepository;
                _unitOfWork = unitOfWork;
                _mapper = mapper;
                _chatNotificationService = chatNotificationService;
                _notificationCountService = notificationCountService;
                _logger = logger;
            }

            public async Task<Response<string>> Handle(RejectFriendRequestCommand command, CancellationToken cancellationToken)
            {
                var dateNow = UtilsHelper.DateNow();

                // Tìm friend request
                var friendRequest = await _friendRequestRepository.GetOne(fr => 
                    fr.Id == command.FriendRequestId &&
                    fr.ToUserId == command.UserId &&
                    fr.InviteStatus == (int)AppEnums.InviteStatusType.PENDING &&
                    fr.Status == (int)AppEnums.NormalStatus.Active);

                if (friendRequest == null)
                {
                    throw new BadHttpRequestException("Friend request not found or already processed");
                }

                // Cập nhật friend request
                friendRequest.InviteStatus = (int)AppEnums.InviteStatusType.REJECTED;
                friendRequest.Status = (int)AppEnums.NormalStatus.Remove;
                friendRequest.UpdateDate = dateNow;
                friendRequest.UpdateUser = command.UserId;

                _friendRequestRepository.Update(friendRequest);

                // Tạo friendship history cho người reject
                var rejectHistory = new FriendshipHistory
                {
                    UserId = command.UserId,
                    FriendId = friendRequest.FromUserId,
                    Action = (int)AppEnums.FriendshipHistoryStatus.Rejected,
                    Status = (int)AppEnums.NormalStatus.Active,
                    CreateDate = dateNow,
                    CreateUser = command.UserId
                };

                _friendshipHistoryRepository.Add(rejectHistory);

                // Tạo friendship history cho người gửi request (để tracking đầy đủ)
                var senderHistory = new FriendshipHistory
                {
                    UserId = friendRequest.FromUserId,
                    FriendId = command.UserId,
                    Action = (int)AppEnums.FriendshipHistoryStatus.Rejected,
                    Status = (int)AppEnums.NormalStatus.Active,
                    CreateDate = dateNow,
                    CreateUser = command.UserId
                };

                _friendshipHistoryRepository.Add(senderHistory);

                await _unitOfWork.SaveChangesAsync(cancellationToken);

                // Gửi notification cho người gửi request (FromUserId)
                try
                {
                    await _chatNotificationService.NotifyFriendRequestRejectedAsync(
                        friendRequest.FromUserId,
                        friendRequest.ToUserId,
                        "You", 
                        cancellationToken);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, $"Error sending friend request rejected notification: {ex.Message}");
                }

                // Gửi notification cho người reject request
                await _chatNotificationService.SendNotificationToUserAsync(
                    friendRequest.ToUserId, 
                    "FriendRequestEvent", 
                    new
                    {
                        Event = "FriendRequestRejected",
                        Message = $"You have rejected the friend request from {friendRequest.FromUserId}",
                        FriendInfo = new
                        {
                            UserId = friendRequest.FromUserId
                        },
                        Timestamp = dateNow
                    }, 
                    cancellationToken);

                // Gửi notification cho người gửi request
                await _chatNotificationService.SendNotificationToUserAsync(
                    friendRequest.FromUserId, 
                    "FriendRequestEvent", 
                    new
                    {
                        Event = "FriendRequestRejected",
                        Message = $"You have rejected the friend request from {friendRequest.FromUserId}",
                        FriendInfo = new
                        {
                            UserId = friendRequest.FromUserId
                        },
                        Timestamp = dateNow
                    }, 
                    cancellationToken);

                // Gửi notification counts cho cả 2 users
                try
                {
                    await _notificationCountService.SendNotificationCountsToUsersAsync(
                        new[] { friendRequest.FromUserId, friendRequest.ToUserId }, 
                        cancellationToken);
                    
                    _logger.LogInformation($"Sent notification counts to users {friendRequest.FromUserId} and {friendRequest.ToUserId} after rejecting friend request");
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, $"Error sending notification counts after rejecting friend request from {friendRequest.FromUserId} to {friendRequest.ToUserId}");
                }

                return new Response<string>(AppEnums.ResponseResult.SUCCESS)
                {
                    Message = "Friend request rejected successfully"
                };
            }
        }
    }
} 