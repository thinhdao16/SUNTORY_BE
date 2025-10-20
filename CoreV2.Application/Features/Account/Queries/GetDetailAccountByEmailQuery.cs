using AutoMapper;
using CoreV2.Application.Repositories;
using CoreV2.Domain.Constants;
using CoreV2.Domain.Models.Account;
using MediatR;
using System.ComponentModel.DataAnnotations;

namespace CoreV2.Application.Features.Account.Queries
{
    public class GetDetailAccountByEmailQuery : IRequest<AccountModel>
    {
        [Required]
        public required string Email { get; set; }

        public class GetDetailAccountByEmailQueryHandler : IRequestHandler<GetDetailAccountByEmailQuery, AccountModel>
        {
            private readonly IUserRepository _userRepository;
            private readonly IMapper _mapper;

            public GetDetailAccountByEmailQueryHandler(IUserRepository userRepository,
                IMapper mapper)
            {
                _userRepository = userRepository;
                _mapper = mapper;
            }

            public async Task<AccountModel> Handle(GetDetailAccountByEmailQuery query, CancellationToken cancellationToken)
            {
                var entity = await _userRepository.GetOne(filter: a => a.Email.Equals(query.Email)
                    && a.Status != Convert.ToInt32(AppEnums.NormalStatus.Remove));

                var account = _mapper.Map<AccountModel>(entity);

                return account;
            }
        }
    }
}

