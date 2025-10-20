using AutoMapper;
using CoreV2.Application.Repositories;
using CoreV2.Domain.Constants;
using CoreV2.Domain.Models.Account;
using MediatR;
using Microsoft.AspNetCore.Http;
using System.ComponentModel.DataAnnotations;

namespace CoreV2.Application.Features.Account.Queries
{
    public class CheckValidSenConfirmEmailUserQuery : IRequest<AccountModel>
    {
        [Required]
        public required string Email { get; set; }

        public class CheckValidSenConfirmEmailUserQueryHandler : IRequestHandler<CheckValidSenConfirmEmailUserQuery, AccountModel>
        {
            private readonly IUserRepository _userRepository;
            private readonly IMapper _mapper;

            public CheckValidSenConfirmEmailUserQueryHandler(IUserRepository userRepository,
                IMapper mapper)
            {
                _userRepository = userRepository;
                _mapper = mapper;
            }

            public async Task<AccountModel> Handle(CheckValidSenConfirmEmailUserQuery query, CancellationToken cancellationToken)
            {
                var entity = await _userRepository.GetOne(filter: a => a.Email.Equals(query.Email.Trim())
                    && a.Status == Convert.ToInt32(AppEnums.UserStatus.ConfirmEmail));

                if (entity == null)
                {
                    throw new BadHttpRequestException("This email is not valid for confirmation email");
                }

                var account = _mapper.Map<AccountModel>(entity);

                return account;
            }
        }
    }
}

