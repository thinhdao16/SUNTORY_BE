using AutoMapper;
using CoreV2.Application.Repositories;
using CoreV2.Domain.Constants;
using CoreV2.Domain.Models.Account;
using MediatR;
using System.ComponentModel.DataAnnotations;

namespace CoreV2.Application.Features.Account.Queries
{
    public class GetDetailAccountQuery : IRequest<AccountModel>
    {
        [Required]
        public required ulong Id { get; set; }

        public class GetDetailAccountQueryHandler : IRequestHandler<GetDetailAccountQuery, AccountModel>
        {
            private readonly IUserRepository _userRepository;
            private readonly IMapper _mapper;

            public GetDetailAccountQueryHandler(IUserRepository userRepository,
                IMapper mapper)
            {
                _userRepository = userRepository;
                _mapper = mapper;
            }

            public async Task<AccountModel> Handle(GetDetailAccountQuery query, CancellationToken cancellationToken)
            {
                var entity = await _userRepository.GetOne(filter: a => a.Id == query.Id
                    && a.Status != Convert.ToInt32(AppEnums.NormalStatus.Remove));

                var account = _mapper.Map<AccountModel>(entity);

                return account;
            }
        }
    }
}

