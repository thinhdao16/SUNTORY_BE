using AutoMapper;
using CoreV2.Domain.Entities;
using CoreV2.Domain.Models.Chat;
using System.Linq;
using CoreV2.Application.Helpers;
using CoreV2.Domain.Constants;
using System.Collections.Generic;
using System;
using CoreV2.Application.Extensions;

namespace CoreV2.Application.Features.Chat.Profiles
{
    public class ChatProfile : Profile
    {
        public ChatProfile()
        {
            CreateMap<ChatParticipant, ChatParticipantListModel>()
                .ForMember(dest => dest.ChatInfo, opt => opt.MapFrom(src => src.ChatInfo))
                .ForMember(dest => dest.User, opt => opt.MapFrom(src => src.User))
                .ForMember(dest => dest.BotInfo, opt => opt.MapFrom(src => src.BotInfo));

            CreateMap<User, UserModel>();

            CreateMap<ChatInfo, ChatInfoModel>();

            CreateMap<ChatInfo, ChatInfoDetailModel>();

            CreateMap<ChatInfo, ChatHistoryModel>()
                .ForMember(dest => dest.LastMessageInfo, opt => opt.MapFrom(src => src.LastMessage));

            CreateMap<ChatAttachment, ChatAttachmentModel>()
                .ForMember(dest => dest.CreateUser, opt => opt.MapFrom(src => src.CreateUserNavigation));

            CreateMap<BotInfo, BotInfoModel>();

            CreateMap<ReactionType, ReactionTypeListModel>();

            CreateMap<ChatMessage, ChatMessageListModel>()
                .ForMember(dest => dest.UserName, opt => opt.MapFrom(src =>
                    src.User != null ? $"{src.User.Firstname} {src.User.Lastname}" : null))
                .ForMember(dest => dest.BotName, opt => opt.MapFrom(src =>
                    src.BotInfo != null ? src.BotInfo.Name : null))
                .ForMember(dest => dest.UserAvatar, opt => opt.MapFrom(src =>
                    src.User != null ? src.User.Avatar : null))
                .ForMember(dest => dest.BotAvatarUrl, opt => opt.MapFrom(src =>
                    src.BotInfo != null ? src.BotInfo.AvatarUrl : null))
                .ForMember(dest => dest.ChatAttachments, opt => opt.MapFrom(src =>
                    src.ChatAttachments.Where(ca => ca.DeleteDate == null)))
                .ForMember(dest => dest.ChatInfo, opt => opt.MapFrom(src => src.ChatInfo))
                .ForMember(dest => dest.BotInfo, opt => opt.MapFrom(src => src.BotInfo))
                .ForMember(dest => dest.ReplyToMessage, opt => opt.MapFrom(src => src.ReplyToMessage))
                .ForMember(dest => dest.Reactions, opt => opt.MapFrom(src => src.ChatMessageReactions
                    .Where(r => r.DeleteDate == null)
                    .Select(r => new ChatMessageReactionModel
                    {
                        ReactionTypeId = r.ReactionTypeId,
                        ReactionTypeName = r.ReactionType.Name,
                        ReactionTypeEmoji = r.ReactionType.Emoji,
                        UserId = r.UserId,
                        UserName = r.User != null ? (r.User.Firstname + " " + r.User.Lastname) : null
                    }).ToList()))
                .MapDateTimeToLocal(dest => dest.CreateDate, src => src.CreateDate)
                .AfterMap((src, dest) =>
                {
                    // Xử lý tin nhắn bị thu hồi
                    if (src.IsRevoked == 1)
                    {
                        dest.MessageText = string.Empty;
                        dest.ChatAttachments = new List<ChatAttachmentModel>();
                        dest.ReplyToMessage = null;
                    }
                });

            CreateMap<FriendRequest, FriendRequestModel>()
                .ForMember(dest => dest.InviteStatus, opt => opt.MapFrom(src => UtilsHelper.ParseEnum<AppEnums.InviteStatusType>(src.InviteStatus)))
                .ForMember(dest => dest.InviteType, opt => opt.MapFrom(src => UtilsHelper.ParseEnum<AppEnums.InviteType>(src.InviteType)));
        }
    }
}