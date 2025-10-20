using AutoMapper;
using CoreV2.Application.Helpers;
using CoreV2.Domain.Constants;
using CoreV2.Domain.Entities;
using CoreV2.Domain.Models.Account;

namespace CoreV2.Application.Features.Account.Profiles
{
    public class AccountProfile : Profile
    {
        public AccountProfile()
        {
            CreateMap<User, AccountModel>().ReverseMap();

            CreateMap<UserHashCode, UserHashCodeModel>()
                .ForMember(des => des.Type, o => o.MapFrom(src => UtilsHelper.ParseEnum<AppEnums.HashCodeType>(src.Type)))
                .ForMember(des => des.IsUsed, o => o.MapFrom(src => src.IsUsed == 1))
                .ReverseMap()
                .ForMember(des => des.Type, o => o.MapFrom(src => Convert.ToInt32(src.Type)))
                .ForMember(des => des.IsUsed, o => o.MapFrom(src => src.IsUsed ? 1 : 0));

            CreateMap<UserOtp, UserOTPModel>().ReverseMap()
                .ForMember(des => des.IsUsed, o => o.MapFrom(src => src.IsUsed == 1))
                .ReverseMap()
                .ForMember(des => des.Type, o => o.MapFrom(src => Convert.ToInt32(src.Type)));
        }
    }
}

