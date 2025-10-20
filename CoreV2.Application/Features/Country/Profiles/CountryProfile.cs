using AutoMapper;
using CoreV2.Application.Features.Country.Queries;
using CoreV2.Domain.Filters.Country;
using CoreV2.Domain.Models.Country;

namespace CoreV2.Application.Features.Country.Profiles
{
    public class CountryProfile : Profile
    {
        public CountryProfile()
        {
            CreateMap<Domain.Entities.Country, CountryListModel>()
                .ReverseMap();

            // Query
            CreateMap<GetListCountryQuery, CountryQueryFilter>().ReverseMap();

            // Command
        }
    }
}

