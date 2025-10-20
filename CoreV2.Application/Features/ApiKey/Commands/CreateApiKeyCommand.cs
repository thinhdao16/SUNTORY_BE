using AutoMapper;
using CoreV2.Application.Features.LLM.Command;
using CoreV2.Application.Helpers;
using CoreV2.Application.Repositories;
using CoreV2.Application.Repositories.Base;
using CoreV2.Domain.Models.ApiKey;
using CoreV2.Domain.Models.Common;
using MediatR;
using Microsoft.AspNetCore.Http;

namespace CoreV2.Application.Features.ApiKey.Commands
{
    public class CreateApiKeyCommand : BaseFields, IRequest<ApiKeyModel>
    {
        public required string KeyExpiresInDay { get; set; }
        public class CreateApiKeyCommandHandler : IRequestHandler<CreateApiKeyCommand, ApiKeyModel>
        {
            private readonly IApiKeyRepository _apikeyRepository;
            private readonly IUnitOfWork _unitOfWork;
            private readonly IMapper _mapper;
            private readonly IMediator _mediator;

            public CreateApiKeyCommandHandler(IApiKeyRepository apikeyRepository,
                IUnitOfWork unitOfWork,
                IMapper mapper,
                IMediator mediator)
            {
                _apikeyRepository = apikeyRepository;
                _unitOfWork = unitOfWork;
                _mapper = mapper;
                _mediator = mediator;
            }

            public async Task<ApiKeyModel> Handle(CreateApiKeyCommand command, CancellationToken cancellationToken)
            {
                try
                {
                    //create api key
                    var apikeyResponse = await _mediator.Send(new CreateApiKeyLLMCommand { KeyExpiresInDay = command.KeyExpiresInDay });

                    //validate exist
                    var predicate = PredicateBuilder.True<Domain.Entities.ApiKey>();
                    predicate = predicate.And(a => a.ApiKeyValue.Trim().Equals(apikeyResponse.data.api_key.Trim()));
                    var key = await _apikeyRepository.GetOne(filter: predicate);

                    if (key != null)
                    {
                        throw new BadHttpRequestException($"The Api Key is already stored");
                    }

                    var dateNow = UtilsHelper.DateNow();

                    var apikey = new Domain.Entities.ApiKey
                    {
                        ApiKeyValue = apikeyResponse?.data?.api_key,
                        ExpiryDate = apikeyResponse?.data?.expiry_date ?? default(DateTime),
                        CreateDate = dateNow,
                        CreateUser = command.UserId,
                    };

                    _apikeyRepository.Add(apikey);
                    await _unitOfWork.SaveChangesAsync(cancellationToken);

                    return _mapper.Map<ApiKeyModel>(apikey);
                }
                catch (HttpRequestException ex)
                {
                    var statusCode = ex.StatusCode.HasValue ? (int)ex.StatusCode.Value : 500;
                    string errorMessage;

                    switch (statusCode)
                    {
                        case 401:
                            errorMessage = "Unauthorized: Invalid or missing API key.";
                            throw new BadHttpRequestException(errorMessage);

                        case 400:
                            errorMessage = "Bad Request: Invalid parameters.";
                            throw new BadHttpRequestException(errorMessage);

                        case 404:
                            errorMessage = "Not Found: The requested resource does not exist.";
                            throw new KeyNotFoundException(errorMessage);

                        case 500:
                            errorMessage = "Internal Server Error: Something went wrong on the server.";
                            throw new InvalidOperationException(errorMessage);

                        default:
                            errorMessage = $"Request failed with status code {statusCode}: {ex.Message}";
                            throw new HttpRequestException(errorMessage, ex, ex.StatusCode);
                    }
                }
                catch (Exception ex)
                {
                    throw;
                }
            }
        }
    }
}

