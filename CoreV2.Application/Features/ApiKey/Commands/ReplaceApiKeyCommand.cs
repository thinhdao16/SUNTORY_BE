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
    public class ReplaceApiKeyCommand : BaseFields, IRequest<ApiKeyModel>
    {
        public required string ApiKeyValue { get; set; }
        public required ulong Id { get; set; }
        public class ReplaceApiKeyCommandHandler : IRequestHandler<ReplaceApiKeyCommand, ApiKeyModel>
        {
            private readonly IApiKeyRepository _apikeyRepository;
            private readonly IUnitOfWork _unitOfWork;
            private readonly IMapper _mapper;

            public ReplaceApiKeyCommandHandler(IApiKeyRepository apikeyRepository,
                IUnitOfWork unitOfWork,
                IMapper mapper)
            {
                _apikeyRepository = apikeyRepository;
                _unitOfWork = unitOfWork;
                _mapper = mapper;
            }

            public async Task<ApiKeyModel> Handle(ReplaceApiKeyCommand command, CancellationToken cancellationToken)
            {

                //add new apikey
                var new_apikey_filter = _mapper.Map<ApiKeyCommandFilter>(command);
                var new_apikey_predicate = ApiKeyPredicate.ApiKeyInActiveCommandFilter(new_apikey_filter);
                var new_apikey_apikey = await _apikeyRepository.GetOne(filter: new_apikey_predicate, cancellationToken: cancellationToken);

                if (new_apikey_apikey == null)
                {
                    throw new BadHttpRequestException("This apikey is not valid");
                }

                var dateNow = UtilsHelper.DateNow();

                new_apikey_apikey.OrganizationId = command.OrganizationId;
                new_apikey_apikey.Status = Convert.ToInt32(AppEnums.NormalStatus.Active);
                new_apikey_apikey.UpdateDate = dateNow;
                new_apikey_apikey.UpdateUser = command.UserId;

                _apikeyRepository.Update(new_apikey_apikey);

                //get apikey
                var filter = _mapper.Map<ApiKeyCommandFilter>(command);
                var predicate = ApiKeyPredicate.BaseCommandFilter(filter);
                var apikey = await _apikeyRepository.GetOne(filter: predicate, cancellationToken: cancellationToken);

                //remove old apikey
                if (apikey == null)
                {
                    throw new BadHttpRequestException("This apikey is not valid");
                }

                apikey.Status = Convert.ToInt32(AppEnums.NormalStatus.Remove);
                apikey.DeleteDate = dateNow;
                apikey.DeleteUser = command.UserId;

                _apikeyRepository.Update(apikey);

                //save change
                await _unitOfWork.SaveChangesAsync(cancellationToken);

                //return
                return _mapper.Map<ApiKeyModel>(new_apikey_apikey);
            }
        }
    }
}

