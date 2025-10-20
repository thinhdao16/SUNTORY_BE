using AutoMapper;
using CoreV2.Application.Features.Organization.Commands;
using CoreV2.Application.Features.Organization.Queries;
using CoreV2.Domain.Constants;
using CoreV2.Domain.Entities;
using CoreV2.Domain.Filters.Organization;
using CoreV2.Domain.Models.Organization;

namespace CoreV2.Application.Features.Organization.Profiles
{
    public class OrganizationProfile : Profile
    {
        public OrganizationProfile()
        {
            CreateMap<Domain.Entities.Organization, OrganizationListModel>().ReverseMap();

            CreateMap<Domain.Entities.Organization, OrganizationModel>()
                .ForMember(dest => dest.OrganizationUsers, opt => opt.MapFrom(src => src.OrganizationUsers.Where(a => a.Status == Convert.ToInt32(AppEnums.NormalStatus.Active))))
                .ReverseMap();

            CreateMap<Domain.Entities.Organization, OrganizationSelectionModel>().ReverseMap();
            CreateMap<OrganizationUser, OrganizationUser>().ReverseMap();

            //Command
            CreateMap<CreateOrganizationCommand, OrganizationCommandFilter>().ReverseMap();
            CreateMap<UpdateOrganizationCommand, OrganizationCommandFilter>().ReverseMap();
            CreateMap<ActiveOrganizationCommand, OrganizationCommandFilter>().ReverseMap();
            CreateMap<DisableOrganizationCommand, OrganizationCommandFilter>().ReverseMap();
            CreateMap<DeleteOrganizationCommand, OrganizationCommandFilter>().ReverseMap();
            CreateMap<GetPaginationSelectionOrganizationQuery, OrganizationQueryFilter>().ReverseMap();

            // Query
            CreateMap<GetPaginationOrganizationQuery, OrganizationQueryFilter>().ReverseMap();
            CreateMap<GetDetailOrganizationQuery, OrganizationQueryFilter>().ReverseMap();
            CreateMap<CheckUserInOrganizationQuery, OrganizationUserQueryFilter>()
                .ForMember(dest => dest.MemberId, opt => opt.MapFrom(src => src.UserId))
                .ForMember(dest => dest.FilterOrganizationId, opt => opt.MapFrom(src => src.OrganizationId))
                .ReverseMap();

            CreateMap<RemoveMemberOrganizationCommand, OrganizationUserQueryFilter>().ReverseMap();
        }
    }
}

