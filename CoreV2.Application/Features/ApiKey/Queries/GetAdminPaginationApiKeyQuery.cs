using AutoMapper;
using CoreV2.Application.Features.ApiKey.Predicates;
using CoreV2.Application.Helpers;
using CoreV2.Application.Repositories;
using CoreV2.Domain.Filters.ApiKey;
using CoreV2.Domain.Models.ApiKey;
using CoreV2.Domain.Models.Common;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace CoreV2.Application.Features.ApiKey.Queries
{
    public class GetAdminPaginationApiKeyQuery : BasePaginationQuery, IRequest<Paged<List<ApiKeyListModel>>?>
    {
        [FromQuery(Name = "keyword")]
        public string? Keyword { get; set; }

        public class GetAdminPaginationApiKeyQueryHandler : IRequestHandler<GetAdminPaginationApiKeyQuery, Paged<List<ApiKeyListModel>>?>
        {
            private readonly IApiKeyRepository _apikeyRepository;
            private readonly IMapper _mapper;

            public GetAdminPaginationApiKeyQueryHandler(IApiKeyRepository apikeyRepository,
                IMapper mapper)
            {
                _apikeyRepository = apikeyRepository;
                _mapper = mapper;
            }

            public async Task<Paged<List<ApiKeyListModel>>?> Handle(GetAdminPaginationApiKeyQuery query, CancellationToken cancellationToken)
            {
                var filter = _mapper.Map<ApiKeyQueryFilter>(query);
                var predicate = ApiKeyPredicate.AdminPaginationQueryFilter(filter);

                var paged = await _apikeyRepository.GetPagination(
                    filter: predicate,
                    orderBy: a => a.OrderBy(c => c.Status).OrderByDescending(c => c.CreateDate),
                    pageNumber: query.PageNumber,
                    pageSize: query.PageSize);

                var apikeys = paged.ProjectToList<Domain.Entities.ApiKey, ApiKeyListModel>(_mapper.ConfigurationProvider);

                // Mask ApiKeyValue
                if (apikeys?.Data != null)
                {
                    foreach (var apiKey in apikeys.Data)
                    {
                        apiKey.ApiKeyValue = MaskApiKey(apiKey.ApiKeyValue);
                    }
                }

                return apikeys;
            }

            private string MaskApiKey(string apiKeyValue)
            {
                if (string.IsNullOrEmpty(apiKeyValue) || apiKeyValue.Length < 4)
                {
                    return apiKeyValue;
                }
                return apiKeyValue.Substring(0, 4) + new string('*', 8);
            }
        }
    }
}

