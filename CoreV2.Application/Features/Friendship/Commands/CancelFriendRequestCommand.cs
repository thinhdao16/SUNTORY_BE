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
    public class CancelFriendRequestCommand : BaseFields, IRequest<Response<string>>
    {
        [Required]
        public required ulong FriendRequestId { get; set; }

        public class CancelFriendRequestCommandHandler : IRequestHandler<CancelFriendRequestCommand, Response<string>>
        {
            private readonly IFriendRequestRepository _friendRequestRepository;
            private readonly IFriendshipHistoryRepository _friendshipHistoryRepository;
            private readonly IUnitOfWork _unitOfWork;
            private readonly IMapper _mapper;
            private readonly IChatNotificationService _chatNotificationService;
            private readonly INotificationCountService _notificationCountService;
            private readonly ILogger<CancelFriendRequestCommandHandler> _logger;

            public CancelFriendRequestCommandHandler(
                IFriendRequestRepository friendRequestRepository,
                IFriendshipHistoryRepository friendshipHistoryRepository,
                IUnitOfWork unitOfWork,
                IMapper mapper,
                IChatNotificationService chatNotificationService,
                INotificationCountService notificationCountService,
                ILogger<CancelFriendRequestCommandHandler> logger)
            {
                _friendRequestRepository = friendRequestRepository;
                _friendshipHistoryRepository = friendshipHistoryRepository;
                _unitOfWork = unitOfWork;
                _mapper = mapper;
                _chatNotificationService = chatNotificationService;
                _notificationCountService = notificationCountService;
                _logger = logger;
            }

            public async Task<Response<string>> Handle(CancelFriendRequestCommand command, CancellationToken cancellationToken)
            {
                var dateNow = UtilsHelper.DateNow();

                // Tìm friend request mà user đã gửi
                var friendRequest = await _friendRequestRepository.GetOne(fr => 
                    fr.Id == command.FriendRequestId &&
                    fr.FromUserId == command.UserId &&
                    fr.InviteStatus == (int)AppEnums.InviteStatusType.PENDING &&
                    fr.Status == (int)AppEnums.NormalStatus.Active);

                if (friendRequest == null)
                {
                    throw new BadHttpRequestException("Friend request not found or already processed");
                }

                // Cập nhật friend request thành REJECTED (tương đương với cancelled)
                friendRequest.InviteStatus = (int)AppEnums.InviteStatusType.REJECTED;
                friendRequest.Status = (int)AppEnums.NormalStatus.Remove;
                friendRequest.UpdateDate = dateNow;
                friendRequest.UpdateUser = command.UserId;

                _friendRequestRepository.Update(friendRequest);

                // Tạo friendship history cho người huỷ request
                var cancelHistory = new FriendshipHistory
                {
                    UserId = command.UserId,
                    FriendId = friendRequest.ToUserId,
                    Action = (int)AppEnums.FriendshipHistoryStatus.Rejected,
                    Status = (int)AppEnums.NormalStatus.Active,
                    CreateDate = dateNow,
                    CreateUser = command.UserId
                };

                _friendshipHistoryRepository.Add(cancelHistory);

                // Tạo friendship history cho người nhận request (để tracking đầy đủ)
                var receiverHistory = new FriendshipHistory
                {
                    UserId = friendRequest.ToUserId,
                    FriendId = command.UserId,
                    Action = (int)AppEnums.FriendshipHistoryStatus.Rejected,
                    Status = (int)AppEnums.NormalStatus.Active,
                    CreateDate = dateNow,
                    CreateUser = command.UserId
                };

                _friendshipHistoryRepository.Add(receiverHistory);

                await _unitOfWork.SaveChangesAsync(cancellationToken);

                // Gửi notification cho người nhận request (nếu cần)
                try
                {
                    await _chatNotificationService.NotifyFriendRequestRejectedAsync(
                        command.UserId, 
                        friendRequest.ToUserId, 
                        "Friend request cancelled", 
                        cancellationToken);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Error sending friend request cancelled notification");
                }

                // Gửi notification cho người cancel request
                await _chatNotificationService.SendNotificationToUserAsync(
                    command.UserId, 
                    "FriendRequestEvent", 
                    new
                    {
                        Event = "FriendRequestCancelled",
                        Message = $"You have cancelled the friend request to {friendRequest.ToUserId}",
                        FriendInfo = new
                        {
                            UserId = friendRequest.ToUserId
                        },
                        Timestamp = dateNow
                    }, 
                    cancellationToken);

                // Gửi notification cho người nhận request
                await _chatNotificationService.SendNotificationToUserAsync(
                    friendRequest.ToUserId, 
                    "FriendRequestEvent", 
                    new
                    {
                        Event = "FriendRequestCancelled",
                        Message = $"You have cancelled the friend request to {friendRequest.ToUserId}",
                        FriendInfo = new
                        {
                            UserId = friendRequest.ToUserId
                        },
                        Timestamp = dateNow
                    }, 
                    cancellationToken);

                // Gửi notification counts cho cả 2 users
                try
                {
                    await _notificationCountService.SendNotificationCountsToUsersAsync(
                        new[] { command.UserId, friendRequest.ToUserId }, 
                        cancellationToken);
                    
                    _logger.LogInformation($"Sent notification counts to users {command.UserId} and {friendRequest.ToUserId} after cancelling friend request");
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, $"Error sending notification counts after cancelling friend request from {command.UserId} to {friendRequest.ToUserId}");
                }

                return new Response<string>(AppEnums.ResponseResult.SUCCESS)
                {
                    Message = "Friend request cancelled successfully",
                    Data = "Friend request has been cancelled"
                };
            }
        }
    }
} 