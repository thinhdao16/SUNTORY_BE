using AutoMapper;
using CoreV2.Application.Features.ApiKey.Predicates;
using CoreV2.Application.Repositories;
using CoreV2.Domain.Filters.ApiKey;
using CoreV2.Domain.Models.ApiKey;
using CoreV2.Domain.Models.Common;
using MediatR;

namespace CoreV2.Application.Features.ApiKey.Queries
{
    public class GetDetailApiKeyQuery : BaseDetailQuery, IRequest<ApiKeyModel>
    {
        public class GetDetailApiKeyQueryHandler : IRequestHandler<GetDetailApiKeyQuery, ApiKeyModel>
        {
            private readonly IApiKeyRepository _apikeyRepository;
            private readonly IMapper _mapper;

            public GetDetailApiKeyQueryHandler(IApiKeyRepository apikeyRepository,
                IMapper mapper)
            {
                _apikeyRepository = apikeyRepository;
                _mapper = mapper;
            }

            public async Task<ApiKeyModel> Handle(GetDetailApiKeyQuery query, CancellationToken cancellationToken)
            {
                var filter = _mapper.Map<ApiKeyQueryFilter>(query);
                var predicate = ApiKeyPredicate.GetDetailApiKeyQueryFilter(filter);

                var apikey = await _apikeyRepository.GetOne<ApiKeyModel>(
                    filter: predicate,
                    cancellationToken: cancellationToken);

                return apikey;
            }
        }
    }
}

