using AutoMapper;
using CoreV2.Application.Helpers;
using CoreV2.Domain.Constants;
using CoreV2.Domain.Entities;
using CoreV2.Domain.Models.User;
using System;

namespace CoreV2.Application.Features.Friendship.Profiles
{
    public class FriendRequestProfile : Profile
    {
        public FriendRequestProfile()
        {
            // Mapping cho User sang UserListModel
            CreateMap<Domain.Entities.User, UserListModel>()
                .ForMember(dest => dest.Type, opt => opt.MapFrom(src => UtilsHelper.ParseEnum<AppEnums.UserType>(Convert.ToInt32(src.Type))))
                .ForMember(dest => dest.Gender, opt => opt.MapFrom(src => UtilsHelper.ParseEnum<AppEnums.Gender>(Convert.ToInt32(src.Gender))))
                .ReverseMap()
                .ForMember(dest => dest.Type, o => o.MapFrom(src => Convert.ToInt32(src.Type)))
                .ForMember(dest => dest.Gender, o => o.MapFrom(src => Convert.ToInt32(src.Gender)));

            CreateMap<FriendRequest, FriendRequestListModel>()
                .ForMember(dest => dest.InviteStatus, opt => opt.MapFrom(src => UtilsHelper.ParseEnum<AppEnums.InviteStatusType>(src.InviteStatus)))
                .ForMember(dest => dest.InviteType, opt => opt.MapFrom(src => UtilsHelper.ParseEnum<AppEnums.InviteType>(src.InviteType)))
                .ForMember(dest => dest.FromUser, opt => opt.MapFrom(src => src.FromUser))
                .ForMember(dest => dest.ToUser, opt => opt.MapFrom(src => src.ToUser))
                .ReverseMap()
                .ForMember(dest => dest.InviteStatus, opt => opt.MapFrom(src => Convert.ToInt32(src.InviteStatus)))
                .ForMember(dest => dest.InviteType, opt => opt.MapFrom(src => Convert.ToInt32(src.InviteType)));
        }
    }
} 