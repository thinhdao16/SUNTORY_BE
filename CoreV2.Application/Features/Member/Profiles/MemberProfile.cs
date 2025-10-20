using AutoMapper;
using CoreV2.Application.Features.Member.Commands;
using CoreV2.Application.Features.Member.Queries;
using CoreV2.Application.Helpers;
using CoreV2.Domain.Constants;
using CoreV2.Domain.Entities;
using CoreV2.Domain.Filters.Member;
using CoreV2.Domain.Models.Member;

namespace CoreV2.Application.Features.Member.Profiles
{
    public class MemberProfile : Profile
    {
        public MemberProfile()
        {
            CreateMap<OrganizationUser, OrganizationUserModel>().ReverseMap();
            CreateMap<User, MemberSelectionModel>().ReverseMap();

            CreateMap<User, MemberListModel>()
                .ForMember(dest => dest.Type, opt => opt.MapFrom(src => UtilsHelper.ParseEnum<AppEnums.UserType>(Convert.ToInt32(src.Type))))
                .ForMember(dest => dest.Gender, opt => opt.MapFrom(src => UtilsHelper.ParseEnum<AppEnums.Gender>(Convert.ToInt32(src.Gender))))
                .ForMember(dest => dest.MemberOrganizationNames, opt => opt.MapFrom(src => string.Join(", ", src.OrganizationUserUsers.Where(a => a.Status == Convert.ToInt32(AppEnums.NormalStatus.Active)).Select(ouu => ouu.Organization.Name))))
                .ReverseMap()
                .ForMember(dest => dest.Type, o => o.MapFrom(src => Convert.ToInt32(src.Type)))
                .ForMember(dest => dest.Gender, o => o.MapFrom(src => Convert.ToInt32(src.Gender)));

            CreateMap<User, MemberModel>()
                .ForMember(dest => dest.OrganizationUsers, opt => opt.MapFrom(src => src.OrganizationUserUsers.Where(a => a.Status == Convert.ToInt32(AppEnums.NormalStatus.Active))))
                .ForMember(dest => dest.Type, opt => opt.MapFrom(src => UtilsHelper.ParseEnum<AppEnums.UserType>(Convert.ToInt32(src.Type))))
                .ForMember(dest => dest.Gender, opt => opt.MapFrom(src => UtilsHelper.ParseEnum<AppEnums.Gender>(Convert.ToInt32(src.Gender))))
                .ReverseMap()
                .ForMember(dest => dest.Type, o => o.MapFrom(src => Convert.ToInt32(src.Type)))
                .ForMember(dest => dest.Gender, o => o.MapFrom(src => Convert.ToInt32(src.Gender)));

            //Command
            CreateMap<CreateMemberCommand, MemberCommandFilter>().ReverseMap();
            CreateMap<UpdateMemberCommand, MemberCommandFilter>().ReverseMap();
            CreateMap<DeleteMemberCommand, MemberCommandFilter>().ReverseMap();

            //Query
            CreateMap<GetDetailMemberQuery, MemberQueryFilter>().ReverseMap();
            CreateMap<GetPaginationMemberQuery, MemberListFilter>().ReverseMap();
            CreateMap<GetPaginationSelectionMemberQuery, MemberQueryFilter>().ReverseMap();
        }
    }
}
