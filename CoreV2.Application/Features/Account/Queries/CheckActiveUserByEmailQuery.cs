using AutoMapper;
using CoreV2.Application.Repositories;
using CoreV2.Domain.Constants;
using CoreV2.Domain.Models.Account;
using MediatR;
using Microsoft.AspNetCore.Http;
using System.ComponentModel.DataAnnotations;

namespace CoreV2.Application.Features.Account.Queries
{
    public class CheckActiveUserByEmailQuery : IRequest<AccountModel>
    {
        [Required]
        public required string Email { get; set; }

        public class CheckActiveUserByEmailQueryHandler : IRequestHandler<CheckActiveUserByEmailQuery, AccountModel>
        {
            private readonly IUserRepository _userRepository;
            private readonly IMapper _mapper;

            public CheckActiveUserByEmailQueryHandler(IUserRepository userRepository,
                IMapper mapper)
            {
                _userRepository = userRepository;
                _mapper = mapper;
            }

            public async Task<AccountModel> Handle(CheckActiveUserByEmailQuery query, CancellationToken cancellationToken)
            {
                var entity = await _userRepository.GetOne(filter: a => a.Email.Equals(query.Email.Trim()));

                if (entity == null)
                {
                    throw new BadHttpRequestException("This user do not exist in this system");
                }

                if (entity.Status == Convert.ToInt32(AppEnums.UserStatus.ConfirmEmail))
                {
                    throw new BadHttpRequestException($"[Confirm Email] Email is unconfirmed, please confirm it first.");
                }
                else if (entity.Status == Convert.ToInt32(AppEnums.UserStatus.OTPEmail))
                {
                    throw new BadHttpRequestException($"[OTP Email] Email is unconfirmed, please confirm it first.");
                }
                else if (entity.Status != Convert.ToInt32(AppEnums.UserStatus.Active))
                {
                    throw new BadHttpRequestException("This user do not exist in this system");
                }

                var account = _mapper.Map<AccountModel>(entity);

                return account;
            }
        }
    }
}

