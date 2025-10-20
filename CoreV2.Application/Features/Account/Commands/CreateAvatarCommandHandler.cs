using AutoMapper;
using CoreV2.Application.Features.S3.Commands;
using CoreV2.Application.Helpers;
using CoreV2.Application.Repositories;
using CoreV2.Application.Repositories.Base;
using CoreV2.Application.Services;
using CoreV2.Domain.Constants;
using CoreV2.Domain.Entities;
using CoreV2.Domain.Models.Common;
using CoreV2.Domain.Models.Organization;
using MediatR;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace CoreV2.Application.Features.Organization.Commands
{
    public class CreateAvatarCommand : BaseFields, IRequest<List<MediaOrganizationModel>>
    {
        [Required]
        public required List<IFormFile> Files { get; set; }

        public class CreateAvatarCommandHandler : IRequestHandler<CreateAvatarCommand, List<MediaOrganizationModel>>
        {
            private readonly IMediator _mediator;
            private readonly IS3Service _s3Service;
            private readonly IMapper _mapper;
            private readonly IUserRepository _userRepository;
            private readonly IUnitOfWork _unitOfWork;
            private readonly IRedisRoomChatService _redisRoomChatService;
            private readonly IChatParticipantRepository _chatParticipantRepository;
            private readonly Config _config;
            private readonly UrlHelper _urlHelper;

            public CreateAvatarCommandHandler(
                IMediator mediator,
                IS3Service s3Service,
                IMapper mapper,
                IUserRepository userRepository,
                IUnitOfWork unitOfWork,
                IRedisRoomChatService redisRoomChatService,
                IChatParticipantRepository chatParticipantRepository,
                IOptions<Config> config,
                UrlHelper urlHelper)
            {
                _mediator = mediator;
                _s3Service = s3Service;
                _mapper = mapper;
                _userRepository = userRepository;
                _unitOfWork = unitOfWork;
                _redisRoomChatService = redisRoomChatService;
                _chatParticipantRepository = chatParticipantRepository;
                _config = config.Value;
                _urlHelper = urlHelper;
            }

            public async Task<List<MediaOrganizationModel>> Handle(CreateAvatarCommand command, CancellationToken cancellationToken)
            {
                if (command.Files == null || command.Files.Count == 0)
                {
                    throw new BadHttpRequestException("Please input files to store");
                }

                // Lấy thông tin user hiện tại
                var user = await _userRepository.GetOne(
                    filter: u => u.Id == command.UserId && u.Status == Convert.ToInt32(AppEnums.NormalStatus.Active),
                    cancellationToken: cancellationToken);

                if (user == null)
                {
                    throw new BadHttpRequestException("User not found or not active");
                }

                var dateNow = UtilsHelper.DateNow();
                var medium = new List<MediaOrganizationModel>();
                string? firstS3Key = null;

                foreach (var file in command.Files)
                {
                    if (file != null && file.Length > 0)
                    {
                        // Upload file to S3 using CreateS3FileInfoCommand
                        var createS3Command = new CreateS3FileInfoCommand
                        {
                            File = file,
                            UserId = command.UserId,
                            SubPath = "Avatar",
                            FileName = file.FileName
                        };

                        var s3FileInfo = await _mediator.Send(createS3Command, cancellationToken);
                        
                        // Get public URL from S3 key
                        var publicUrl = _s3Service.GetPublicUrlAsync(s3FileInfo.S3Key);

                        var media = new MediaOrganizationModel
                        {
                            Name = s3FileInfo.S3Key, // Lưu S3 key thay vì fileName
                            LinkImage = publicUrl    // Public URL từ S3
                        };

                        medium.Add(media);

                        // Lưu S3 key đầu tiên để cập nhật Avatar của User
                        if (firstS3Key == null)
                        {
                            firstS3Key = s3FileInfo.S3Key;
                        }
                    }
                }

                // Cập nhật Avatar của User với S3 key đầu tiên
                if (!string.IsNullOrEmpty(firstS3Key))
                {
                    user.Avatar = firstS3Key;
                    user.UpdateDate = dateNow;
                    user.UpdateUser = command.UserId;

                    _userRepository.Update(user);
                    await _unitOfWork.SaveChangesAsync(cancellationToken);

                    // Cập nhật Redis cache cho tất cả RoomChat của user
                    await UpdateRedisCacheForUserRoomsAsync(command.UserId, firstS3Key, cancellationToken);
                }

                return medium;
            }

            /// <summary>
            /// Cập nhật Redis cache cho tất cả RoomChat của user khi avatar thay đổi
            /// </summary>
            private async Task UpdateRedisCacheForUserRoomsAsync(ulong userId, string newAvatarS3Key, CancellationToken cancellationToken)
            {
                try
                {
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
                                newAvatarS3Key, 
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
                    // Log lỗi nhưng không ảnh hưởng đến việc upload avatar
                    // Có thể thêm logger ở đây nếu cần
                }
            }

            /// <summary>
            /// Cập nhật Redis cache cho một room chat cụ thể
            /// </summary>
            private async Task UpdateRedisCacheForRoomAsync(string chatCode, Domain.Entities.User otherUser, string newAvatarS3Key, CancellationToken cancellationToken)
            {
                try
                {
                    // Lấy thông tin room chat hiện tại từ Redis
                    var existingRoomChat = await _redisRoomChatService.GetRoomChatAsync(chatCode, cancellationToken);
                    
                    if (existingRoomChat != null)
                    {
                        // Cập nhật AvatarRoomChat với avatar mới của user (sử dụng public URL từ S3)
                        var publicUrl = _s3Service.GetPublicUrlAsync(newAvatarS3Key);
                        existingRoomChat.AvatarRoomChat = publicUrl;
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
                            var publicUrl = _s3Service.GetPublicUrlAsync(newAvatarS3Key);
                            roomChatToUpdate.AvatarRoomChat = publicUrl;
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
