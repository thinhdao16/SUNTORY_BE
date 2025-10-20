using AutoMapper;
using CoreV2.Application.Features.ApiKey.Predicates;
using CoreV2.Application.Features.LLM.Command;
using CoreV2.Application.Repositories;
using CoreV2.Domain.Filters.ApiKey;
using CoreV2.Domain.Models.ApiKey;
using CoreV2.Domain.Models.Common;
using MediatR;
using Microsoft.AspNetCore.Http;
using static Microsoft.EntityFrameworkCore.DbLoggerCategory.Database;

namespace CoreV2.Application.Features.ApiKey.Queries
{
    public class GetDetailByUserOrganizationlApiKeyQuery : BaseFields, IRequest<ApiKeyModel>
    {
        public class GetDetailByUserOrganizationlApiKeyQueryHandler : IRequestHandler<GetDetailByUserOrganizationlApiKeyQuery, ApiKeyModel>
        {
            private readonly IApiKeyRepository _apikeyRepository;
            private readonly IMapper _mapper;
            private readonly IMediator _mediator;

            public GetDetailByUserOrganizationlApiKeyQueryHandler(IApiKeyRepository apikeyRepository,
                IMapper mapper,
                IMediator mediator)
            {
                _apikeyRepository = apikeyRepository;
                _mapper = mapper;
                _mediator = mediator;
            }

            public async Task<ApiKeyModel> Handle(GetDetailByUserOrganizationlApiKeyQuery query, CancellationToken cancellationToken)
            {
                var filter = _mapper.Map<ApiKeyQueryFilter>(query);
                var predicate = ApiKeyPredicate.DetailUserOrganizationQueryFilter(filter);

                var apikey = await _apikeyRepository.GetOne<ApiKeyModel>(
                    filter: predicate,
                    orderBy: a => a.OrderByDescending(c => c.CreateDate));

                if (apikey == null)
                {
                    throw new UnauthorizedAccessException("Unauthorized: Invalid or missing API key.");
                }

                //validate api key
                var apikeyResponse = await _mediator.Send(new ValidateApiKeyCommand { ApiKeyValue = apikey.ApiKeyValue });

                return apikey;
            }
        }
    }
}

