using AutoMapper;
using CoreV2.Application.Helpers;
using CoreV2.Domain.Constants;
using CoreV2.Domain.Entities;
using CoreV2.Domain.Filters.User;
using CoreV2.Domain.Models.User;

namespace CoreV2.Application.Features.Friendship.Profiles
{
    public class UserProfile : Profile
    {
        public UserProfile()
        {
            CreateMap<Domain.Entities.User, UserListModel>()
                .ForMember(dest => dest.Type, opt => opt.MapFrom(src => UtilsHelper.ParseEnum<AppEnums.UserType>(Convert.ToInt32(src.Type))))
                .ForMember(dest => dest.Gender, opt => opt.MapFrom(src => UtilsHelper.ParseEnum<AppEnums.Gender>(Convert.ToInt32(src.Gender))))
                .ReverseMap()
                .ForMember(dest => dest.Type, o => o.MapFrom(src => Convert.ToInt32(src.Type)))
                .ForMember(dest => dest.Gender, o => o.MapFrom(src => Convert.ToInt32(src.Gender)));

            //Query
            CreateMap<Features.Friendship.Queries.GetPaginationUserQuery, UserQueryFilter>().ReverseMap();
        }
    }
} 