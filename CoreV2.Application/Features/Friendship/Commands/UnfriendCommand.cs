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
using System.ComponentModel.DataAnnotations;

namespace CoreV2.Application.Features.Friendship.Commands
{
    public class UnfriendCommand : BaseFields, IRequest<Response<string>>
    {
        [Required]
        public required ulong FriendUserId { get; set; }

        public class UnfriendCommandHandler : IRequestHandler<UnfriendCommand, Response<string>>
        {
            private readonly IFriendshipRepository _friendshipRepository;
            private readonly IFriendshipHistoryRepository _friendshipHistoryRepository;
            private readonly IUserRepository _userRepository;
            private readonly IUnitOfWork _unitOfWork;
            private readonly IMapper _mapper;
            private readonly IChatNotificationService _chatNotificationService;
            public UnfriendCommandHandler(
                IFriendshipRepository friendshipRepository,
                IFriendshipHistoryRepository friendshipHistoryRepository,
                IUserRepository userRepository,
                IUnitOfWork unitOfWork,
                IMapper mapper,
                IChatNotificationService chatNotificationService)
            {
                _friendshipRepository = friendshipRepository;
                _friendshipHistoryRepository = friendshipHistoryRepository;
                _userRepository = userRepository;
                _unitOfWork = unitOfWork;
                _mapper = mapper;
                _chatNotificationService = chatNotificationService;
            }

            public async Task<Response<string>> Handle(UnfriendCommand command, CancellationToken cancellationToken)
            {
                if (command.UserId == command.FriendUserId)
                {
                    throw new BadHttpRequestException("Cannot unfriend yourself");
                }

                var dateNow = UtilsHelper.DateNow();

                // Kiểm tra friend user có tồn tại không
                var friendUser = await _userRepository.GetOne(u => u.Id == command.FriendUserId && u.Status == (int)AppEnums.UserStatus.Active);
                if (friendUser == null)
                {
                    throw new BadHttpRequestException("Friend user not found or inactive");
                }

                // Tìm friendship record
                var friendship = await _friendshipRepository.GetOne(f => 
                    ((f.UserId == command.UserId && f.FriendId == command.FriendUserId) ||
                     (f.UserId == command.FriendUserId && f.FriendId == command.UserId)) &&
                    f.Status == (int)AppEnums.NormalStatus.Active);

                if (friendship == null)
                {
                    throw new BadHttpRequestException("Friendship not found or already removed");
                }

                // Chuyển friendship status thành Remove
                friendship.Status = (int)AppEnums.NormalStatus.Remove;
                friendship.UpdateDate = dateNow;
                friendship.UpdateUser = command.UserId;

                _friendshipRepository.Update(friendship);

                // Tạo friendship history cho user hiện tại
                var userHistory = new FriendshipHistory
                {
                    UserId = command.UserId,
                    FriendId = command.FriendUserId,
                    Action = (int)AppEnums.FriendshipHistoryStatus.Unfriend,
                    Status = (int)AppEnums.NormalStatus.Active,
                    CreateDate = dateNow,
                    CreateUser = command.UserId
                };

                _friendshipHistoryRepository.Add(userHistory);

                // Tạo friendship history cho friend user (để tracking đầy đủ)
                var friendHistory = new FriendshipHistory
                {
                    UserId = command.FriendUserId,
                    FriendId = command.UserId,
                    Action = (int)AppEnums.FriendshipHistoryStatus.Unfriend,
                    Status = (int)AppEnums.NormalStatus.Active,
                    CreateDate = dateNow,
                    CreateUser = command.UserId
                };

                _friendshipHistoryRepository.Add(friendHistory);

                await _unitOfWork.SaveChangesAsync(cancellationToken);

                // Gửi notification cho người unfriend
                await _chatNotificationService.SendNotificationToUserAsync(
                    command.UserId, 
                    "FriendRequestEvent", 
                    new
                    {
                        Event = "Unfriend",
                        Message = $"You have unfriended {command.FriendUserId}",
                        FriendInfo = new
                        {
                            UserId = command.FriendUserId
                        },
                        Timestamp = dateNow
                    }, 
                    cancellationToken);

                // Gửi notification cho người bị unfriend
                await _chatNotificationService.SendNotificationToUserAsync(
                    command.FriendUserId, 
                    "FriendRequestEvent", 
                    new
                    {
                        Event = "Unfriend",
                        Message = $"You have unfriended {command.UserId}",
                        FriendInfo = new
                        {
                            UserId = command.UserId
                        },
                        Timestamp = dateNow
                    }, 
                    cancellationToken);

                return new Response<string>(AppEnums.ResponseResult.SUCCESS)
                {
                    Message = "Unfriend successful"
                };
            }
        }
    }
} 