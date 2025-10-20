using AutoMapper;
using AutoMapper.QueryableExtensions;
using CoreV2.Application.Features.Country.Predicates;
using CoreV2.Application.Repositories;
using CoreV2.Domain.Filters.Country;
using CoreV2.Domain.Models.Common;
using CoreV2.Domain.Models.Country;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace CoreV2.Application.Features.Country.Queries
{
    public class GetListCountryQuery : BaseFields, IRequest<List<CountryListModel>>
    {
        public class GetListCountryQueryHandler : IRequestHandler<GetListCountryQuery, List<CountryListModel>>
        {
            private readonly ICountryRepository _countryRepository;
            private readonly IMapper _mapper;

            public GetListCountryQueryHandler(ICountryRepository countryRepository,
                IMapper mapper)
            {
                _countryRepository = countryRepository;
                _mapper = mapper;
            }

            public async Task<List<CountryListModel>> Handle(GetListCountryQuery query, CancellationToken cancellationToken)
            {
                var predicate = CountryPredicate.BaseQueryFilter(_mapper.Map<CountryQueryFilter>(query));

                var countries = await _countryRepository.Get(filter: predicate,
                        orderBy: a => a.OrderBy(c => c.Status).OrderBy(c => c.Code))
                    .ProjectTo<CountryListModel>(_mapper.ConfigurationProvider)
                    .ToListAsync();

                return countries;
            }
        }
    }
}

