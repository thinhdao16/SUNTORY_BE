using AutoMapper;
using CoreV2.Application.Helpers;
using CoreV2.Application.Repositories;
using CoreV2.Application.Repositories.Base;
using CoreV2.Application.Services;
using CoreV2.Domain.Constants;
using CoreV2.Domain.Models.Account;
using CoreV2.Domain.Models.Common;
using MediatR;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace CoreV2.Application.Features.Account.Commands
{
    public class UpdateAccountSimpleCommand : BaseFields, IRequest<AccountModel>
    {
        public string? FirstName { get; set; }

        public string? LastName { get; set; }

        public DateTime? BirthDay { get; set; }

        public int? Gender { get; set; }

        public string? Image { get; set; }

        public int? Height { get; set; }

        public int? Weight { get; set; }

        public class UpdateAccountSimpleCommandHandler : IRequestHandler<UpdateAccountSimpleCommand, AccountModel>
        {
            private readonly IUserRepository _userRepository;
            private readonly IUnitOfWork _unitOfWork;
            private readonly IMapper _mapper;
            private readonly IRedisRoomChatService _redisRoomChatService;
            private readonly IChatParticipantRepository _chatParticipantRepository;

            public UpdateAccountSimpleCommandHandler(
                IUserRepository userRepository,
                IUnitOfWork unitOfWork,
                IMapper mapper,
                IRedisRoomChatService redisRoomChatService,
                IChatParticipantRepository chatParticipantRepository)
            {
                _userRepository = userRepository;
                _unitOfWork = unitOfWork;
                _mapper = mapper;
                _redisRoomChatService = redisRoomChatService;
                _chatParticipantRepository = chatParticipantRepository;
            }

            public async Task<AccountModel> Handle(UpdateAccountSimpleCommand command, CancellationToken cancellationToken)
            {
                var dateNow = UtilsHelper.DateNow();

                var user = await _userRepository.GetOne(x => x.Id == command.UserId, cancellationToken: cancellationToken);
                if (user == null)
                {
                    throw new Exception("User not found");
                }

                try
                {
                    bool nameChanged = false;
                    string? oldFirstName = user.Firstname;
                    string? oldLastName = user.Lastname;

                    // Update basic information
                    if (!string.IsNullOrEmpty(command.FirstName))
                    {
                        user.Firstname = command.FirstName.Trim();
                        nameChanged = true;
                    }

                    if (!string.IsNullOrEmpty(command.LastName))
                    {
                        user.Lastname = command.LastName.Trim();
                        nameChanged = true;
                    }

                    if (command.BirthDay.HasValue)
                        user.BirthDay = command.BirthDay.Value;

                    if (command.Gender.HasValue)
                        user.Gender = command.Gender.Value;

                    if (!string.IsNullOrEmpty(command.Image))
                        user.Avatar = command.Image;

                    if (command.Height.HasValue)
                        user.Height = command.Height.Value;

                    if (command.Weight.HasValue)
                        user.Weight = command.Weight.Value;

                    user.UpdateDate = dateNow;
                    user.UpdateUser = command.UserId;

                    _userRepository.Update(user);
                    await _unitOfWork.SaveChangesAsync(cancellationToken);

                    // Cập nhật Redis cache cho tất cả RoomChat của user nếu tên thay đổi
                    if (nameChanged)
                    {
                        await UpdateRedisCacheForUserRoomsAsync(command.UserId, cancellationToken);
                    }

                    return _mapper.Map<AccountModel>(user);
                }
                catch (Exception ex)
                {
                    throw new Exception($"Update account not success: {ex.Message}", ex);
                }
            }

            /// <summary>
            /// Cập nhật Redis cache cho tất cả RoomChat của user khi tên thay đổi
            /// </summary>
            private async Task UpdateRedisCacheForUserRoomsAsync(ulong userId, CancellationToken cancellationToken)
            {
                try
                {
                    // Lấy thông tin user hiện tại để có tên mới
                    var currentUser = await _userRepository.GetOne(u => u.Id == userId, cancellationToken: cancellationToken);
                    if (currentUser == null) return;

                    // Lấy tất cả ChatParticipant của user với thông tin ChatInfo
                    var userChatParticipants = await _chatParticipantRepository.Get(
                        filter: cp => cp.UserId == userId && 
                                     cp.DeleteDate == null && 
                                     cp.ChatInfo.DeleteDate == null &&
                                     cp.ChatInfo.Type == (int)AppEnums.ChatInfoType.UserVsUser,
                        includes: cp => cp.Include(c => c.ChatInfo)
                                            .ThenInclude(ci => ci.ChatParticipants.Where(cp => cp.DeleteDate == null))
                                                .ThenInclude(cp => cp.User)
                        ).ToListAsync(cancellationToken);

                    if (!userChatParticipants.Any())
                    {
                        return; // Không có room chat nào để cập nhật
                    }

                    var updateTasks = new List<Task>();

                    foreach (var participant in userChatParticipants)
                    {
                        var chatInfo = participant.ChatInfo;
                        
                        // Tìm user khác trong UserVsUser chat
                        var otherParticipant = chatInfo.ChatParticipants
                            .FirstOrDefault(cp => cp.UserId != userId && cp.DeleteDate == null && cp.User != null);

                        if (otherParticipant?.User != null)
                        {
                            // Cập nhật Redis cache cho room chat này
                            var updateTask = UpdateRedisCacheForRoomAsync(
                                chatInfo.Code, 
                                otherParticipant.User, 
                                currentUser, 
                                userId,
                                cancellationToken);
                            
                            updateTasks.Add(updateTask);
                        }
                    }

                    // Thực hiện tất cả các cập nhật Redis đồng thời
                    if (updateTasks.Any())
                    {
                        await Task.WhenAll(updateTasks);
                    }
                }
                catch (Exception ex)
                {
                    // Log lỗi nhưng không ảnh hưởng đến việc cập nhật account
                    // Có thể thêm logger ở đây nếu cần
                }
            }

            /// <summary>
            /// Cập nhật Redis cache cho một room chat cụ thể
            /// </summary>
            private async Task UpdateRedisCacheForRoomAsync(string chatCode, Domain.Entities.User otherUser, Domain.Entities.User currentUser, ulong userId, CancellationToken cancellationToken)
            {
                try
                {
                    // Tạo tên mới cho room chat (tên của user khác)
                    string newTitle = $"{currentUser.Firstname ?? ""} {currentUser.Lastname ?? ""}".Trim();
                    if (string.IsNullOrEmpty(newTitle.Trim()))
                    {
                        newTitle = currentUser.UserName ?? "Unknown User";
                    }

                    // Lấy thông tin room chat hiện tại từ Redis
                    var existingRoomChat = await _redisRoomChatService.GetRoomChatAsync(chatCode, cancellationToken);
                    
                    if (existingRoomChat != null)
                    {
                        // Cập nhật Title với tên mới của user khác
                        existingRoomChat.Title = newTitle;
                        existingRoomChat.UpdateDate = DateTime.UtcNow;

                        // Cập nhật room chat trong Redis
                        await _redisRoomChatService.UpdateRoomChatAsync(chatCode, existingRoomChat, cancellationToken);
                    }

                    // Cập nhật danh sách room chat của user khác trong Redis
                    var otherUserId = otherUser.Id;
                    var otherUserRoomChats = await _redisRoomChatService.GetUserRoomChatsAsync(otherUserId, cancellationToken);
                    
                    if (otherUserRoomChats.Any())
                    {
                        // Tìm và cập nhật room chat này trong danh sách của user khác
                        var roomChatToUpdate = otherUserRoomChats.FirstOrDefault(r => r.Code == chatCode);
                        if (roomChatToUpdate != null)
                        {
                            roomChatToUpdate.Title = newTitle;
                            roomChatToUpdate.UpdateDate = DateTime.UtcNow;
                            
                            // Cập nhật danh sách room chat của user khác
                            await _redisRoomChatService.UpdateUserRoomChatsAsync(otherUserId, otherUserRoomChats, cancellationToken);
                        }
                    }
                }
                catch (Exception ex)
                {
                    // Log lỗi nhưng không ảnh hưởng đến việc cập nhật các room chat khác
                    // Có thể thêm logger ở đây nếu cần
                }
            }
        }
    }
}