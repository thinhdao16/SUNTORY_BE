using AutoMapper;
using CoreV2.Application.Features.ApiKey.Predicates;
using CoreV2.Application.Helpers;
using CoreV2.Application.Repositories;
using CoreV2.Application.Repositories.Base;
using CoreV2.Domain.Constants;
using CoreV2.Domain.Filters.ApiKey;
using CoreV2.Domain.Models.Common;
using MediatR;
using Microsoft.AspNetCore.Http;

namespace CoreV2.Application.Features.ApiKey.Commands
{
    public class DeleteApiKeyCommand : BaseFields, IRequest<ulong>
    {
        public required ulong Id { get; set; }

        public class DeleteApiKeyCommandHandler : IRequestHandler<DeleteApiKeyCommand, ulong>
        {
            private readonly IApiKeyRepository _apikeyRepository;
            private readonly IUnitOfWork _unitOfWork;
            private readonly IMapper _mapper;

            public DeleteApiKeyCommandHandler(IApiKeyRepository apikeyRepository,
                IUnitOfWork unitOfWork,
                IMapper mapper)
            {
                _apikeyRepository = apikeyRepository;
                _unitOfWork = unitOfWork;
                _mapper = mapper;
            }

            public async Task<ulong> Handle(DeleteApiKeyCommand command, CancellationToken cancellationToken)
            {
                var filter = _mapper.Map<ApiKeyCommandFilter>(command);
                var predicate = ApiKeyPredicate.BaseCommandFilter(filter);
                var apikey = await _apikeyRepository.GetOne(filter: predicate, cancellationToken: cancellationToken);

                if (apikey == null)
                {
                    throw new BadHttpRequestException("This apikey is not valid");
                }

                var dateNow = UtilsHelper.DateNow();

                apikey.Status = Convert.ToInt32(AppEnums.NormalStatus.Remove);
                apikey.DeleteDate = dateNow;
                apikey.DeleteUser = command.UserId;


                _apikeyRepository.Update(apikey);
                await _unitOfWork.SaveChangesAsync(cancellationToken);

                return apikey.Id;
            }
        }
    }
}

