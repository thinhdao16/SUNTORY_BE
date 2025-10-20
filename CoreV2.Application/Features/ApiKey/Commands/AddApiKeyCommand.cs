using AutoMapper;
using CoreV2.Application.Features.ApiKey.Predicates;
using CoreV2.Application.Helpers;
using CoreV2.Application.Repositories;
using CoreV2.Application.Repositories.Base;
using CoreV2.Domain.Constants;
using CoreV2.Domain.Filters.ApiKey;
using CoreV2.Domain.Models.ApiKey;
using CoreV2.Domain.Models.Common;
using MediatR;
using Microsoft.AspNetCore.Http;

namespace CoreV2.Application.Features.ApiKey.Commands
{
    public class AddApiKeyCommand : BaseFields, IRequest<ApiKeyModel>
    {
        public required string ApiKeyValue { get; set; }
        public class AddApiKeyCommandHandler : IRequestHandler<AddApiKeyCommand, ApiKeyModel>
        {
            private readonly IApiKeyRepository _apikeyRepository;
            private readonly IUnitOfWork _unitOfWork;
            private readonly IMapper _mapper;
            private readonly IMediator _mediator;

            public AddApiKeyCommandHandler(IApiKeyRepository apikeyRepository,
                IUnitOfWork unitOfWork,
                IMapper mapper,
                IMediator mediator)
            {
                _apikeyRepository = apikeyRepository;
                _unitOfWork = unitOfWork;
                _mapper = mapper;
                _mediator = mediator;
            }

            public async Task<ApiKeyModel> Handle(AddApiKeyCommand command, CancellationToken cancellationToken)
            {
                var filter = _mapper.Map<ApiKeyCommandFilter>(command);
                var predicate = ApiKeyPredicate.ApiKeyInActiveCommandFilter(filter);
                var apikey = await _apikeyRepository.GetOne(filter: predicate, cancellationToken: cancellationToken);

                if (apikey == null)
                {
                    throw new BadHttpRequestException("This apikey is not valid");
                }

                var dateNow = UtilsHelper.DateNow();

                apikey.OrganizationId = command.OrganizationId;
                apikey.Status = Convert.ToInt32(AppEnums.NormalStatus.Active);
                apikey.UpdateDate = dateNow;
                apikey.UpdateUser = command.UserId;

                _apikeyRepository.Update(apikey);
                await _unitOfWork.SaveChangesAsync(cancellationToken);

                return _mapper.Map<ApiKeyModel>(apikey);
            }
        }
    }
}

