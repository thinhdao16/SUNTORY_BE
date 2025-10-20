using AutoMapper;
using CoreV2.Application.Features.Organization.Queries;
using CoreV2.MVC.DTOs.Organization;

namespace CoreV2.MVC.Profiles
{
    public class OrganizationDTOProfile : Profile
    {
        public OrganizationDTOProfile()
        {
            CreateMap<GetPaginationOrganizationQuery, OrganizationPaginationDTO>()
                .ReverseMap()
                .ForMember(des => des.Statuses, o => o.MapFrom(src => ParseStringToInt(src.Statuses)));

            CreateMap<GetPaginationSelectionOrganizationQuery, OrganizationPaginationSelectionDTO>()
                .ReverseMap()
                .ForMember(des => des.Ids, o => o.MapFrom(src => ParseStringToInt(src.Ids)));
        }

        private List<int> ParseStringToInt(string? input)
        {
            if (string.IsNullOrWhiteSpace(input))
            {
                return new List<int>();
            }

            return input.Split(",")
                .Where(id => int.TryParse(id, out _))
                .Select(int.Parse)
                .ToList();
        }
    }
}

