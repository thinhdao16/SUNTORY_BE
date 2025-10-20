using AutoMapper;
using CoreV2.Application.Features.Member.Queries;
using CoreV2.MVC.DTOs.Member;

namespace CoreV2.MVC.Profiles
{
    public class MemberDTOProfile : Profile
    {
        public MemberDTOProfile()
        {
            CreateMap<GetPaginationSelectionMemberQuery, MemberPaginationSelectionDTO>()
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

