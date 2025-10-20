using AutoMapper;
using AutoMapper.QueryableExtensions;
using CoreV2.Application.Features.ApiKey.Predicates;
using CoreV2.Application.Repositories;
using CoreV2.Domain.Filters.ApiKey;
using CoreV2.Domain.Models.ApiKey;
using CoreV2.Domain.Models.Common;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace CoreV2.Application.Features.ApiKey.Queries
{
    public class GetListApiKeyQuery : BaseFields, IRequest<List<ApiKeyListModel>>
    {
        public class GetListApiKeyQueryHandler : IRequestHandler<GetListApiKeyQuery, List<ApiKeyListModel>>
        {
            private readonly IApiKeyRepository _apikeyRepository;
            private readonly IMapper _mapper;

            public GetListApiKeyQueryHandler(IApiKeyRepository apikeyRepository,
                IMapper mapper)
            {
                _apikeyRepository = apikeyRepository;
                _mapper = mapper;
            }

            public async Task<List<ApiKeyListModel>> Handle(GetListApiKeyQuery query, CancellationToken cancellationToken)
            {
                var predicate = ApiKeyPredicate.ListQueryFilter(_mapper.Map<ApiKeyQueryFilter>(query));

                var apikey = await _apikeyRepository.Get(filter: predicate,
                        orderBy: a => a.OrderByDescending(c => c.UpdateDate))
                    .ProjectTo<ApiKeyListModel>(_mapper.ConfigurationProvider)
                    .ToListAsync();

                return apikey;
            }
        }
    }
}

