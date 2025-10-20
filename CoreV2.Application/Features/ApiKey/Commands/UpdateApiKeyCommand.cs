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
    public class UpdateApiKeyCommand : BaseFields, IRequest<ApiKeyModel>
    {
        public class UpdateApiKeyCommandHandler : IRequestHandler<UpdateApiKeyCommand, ApiKeyModel>
        {
            private readonly IApiKeyRepository _apikeyRepository;
            private readonly IUnitOfWork _unitOfWork;
            private readonly IMapper _mapper;

            public UpdateApiKeyCommandHandler(IApiKeyRepository apikeyRepository,
                IUnitOfWork unitOfWork,
                IMapper mapper)
            {
                _apikeyRepository = apikeyRepository;
                _unitOfWork = unitOfWork;
                _mapper = mapper;
            }

            public async Task<ApiKeyModel> Handle(UpdateApiKeyCommand command, CancellationToken cancellationToken)
            {
                var filter = _mapper.Map<ApiKeyCommandFilter>(command);
                var predicate = ApiKeyPredicate.BaseCommandFilter(filter);
                var apikey = await _apikeyRepository.GetOne(filter: predicate, cancellationToken: cancellationToken);

                if (apikey == null)
                {
                    throw new BadHttpRequestException("This apikey is not valid");
                }

                var dateNow = UtilsHelper.DateNow();

                apikey.UpdateDate = dateNow;
                apikey.UpdateUser = command.UserId;

                _apikeyRepository.Update(apikey);
                await _unitOfWork.SaveChangesAsync(cancellationToken);

                return _mapper.Map<ApiKeyModel>(apikey);
            }
        }
    }
}

