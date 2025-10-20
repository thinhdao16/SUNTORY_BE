using AutoMapper;
using CoreV2.Application.Repositories;
using CoreV2.Domain.Constants;
using CoreV2.Domain.Models.Account;
using MediatR;
using Microsoft.AspNetCore.Http;
using System.ComponentModel.DataAnnotations;

namespace CoreV2.Application.Features.Account.Queries
{
    public class CheckExistEmailUserQuery : IRequest<AccountModel>
    {
        [Required]
        public required string Email { get; set; }

        public class CheckExistEmailUserQueryHandler : IRequestHandler<CheckExistEmailUserQuery, AccountModel>
        {
            private readonly IUserRepository _userRepository;
            private readonly IMapper _mapper;

            public CheckExistEmailUserQueryHandler(IUserRepository userRepository,
                IMapper mapper)
            {
                _userRepository = userRepository;
                _mapper = mapper;
            }

            public async Task<AccountModel> Handle(CheckExistEmailUserQuery query, CancellationToken cancellationToken)
            {
                var entity = await _userRepository.GetOne(filter: a => a.Email.Trim().Equals(query.Email.Trim())
                    && a.Status != Convert.ToInt32(AppEnums.UserStatus.Removed));

                if (entity != null)
                {
                    throw new BadHttpRequestException($"Email {entity.Email} is already registered");
                }

                var account = _mapper.Map<AccountModel>(entity);

                return account;
            }
        }
    }
}

