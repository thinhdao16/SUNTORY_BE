using AutoMapper;
using CoreV2.Application.Helpers;
using CoreV2.Application.Repositories;
using CoreV2.Domain.Models.Account;
using MediatR;
using Microsoft.AspNetCore.Http;
using System.ComponentModel.DataAnnotations;

namespace CoreV2.Application.Features.Auth.Queries
{
    public class CheckValidConfirmQuery : IRequest<UserHashCodeModel>
    {
        [Required]
        public required string HashCode { get; set; }

        public class CheckValidConfirmQueryHandler : IRequestHandler<CheckValidConfirmQuery, UserHashCodeModel>
        {
            private readonly IUserHashCodeRepository _userHashCodeRepository;
            private readonly IMapper _mapper;

            public CheckValidConfirmQueryHandler(IUserHashCodeRepository userHashCodeRepository,
                IMapper mapper)
            {
                _userHashCodeRepository = userHashCodeRepository;
                _mapper = mapper;
            }

            public async Task<UserHashCodeModel> Handle(CheckValidConfirmQuery query, CancellationToken cancellationToken)
            {
                var dateNow = UtilsHelper.DateNow();

                var userHashCode = await _userHashCodeRepository.GetOne<UserHashCodeModel>(filter: a => a.HashCode.Equals(query.HashCode.Trim())
                        && a.IsUsed == 0
                        && a.ExpirationDate >= dateNow,
                    cancellationToken: cancellationToken);

                if (userHashCode == null)
                {
                    throw new BadHttpRequestException("This Hash Code is not valid");
                }

                return userHashCode;
            }
        }
    }
}

