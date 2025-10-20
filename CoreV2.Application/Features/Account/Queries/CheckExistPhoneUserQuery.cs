using AutoMapper;
using CoreV2.Application.Repositories;
using CoreV2.Domain.Constants;
using CoreV2.Domain.Models.Account;
using MediatR;
using Microsoft.AspNetCore.Http;
using System.ComponentModel.DataAnnotations;

namespace CoreV2.Application.Features.Account.Queries
{
    public class CheckExistPhoneUserQuery : IRequest<AccountModel>
    {
        [Required]
        public required string Phone { get; set; }

        public ulong? ExcludeUserId { get; set; } // Để loại trừ user hiện tại khi update

        public class CheckExistPhoneUserQueryHandler : IRequestHandler<CheckExistPhoneUserQuery, AccountModel>
        {
            private readonly IUserRepository _userRepository;
            private readonly IMapper _mapper;

            public CheckExistPhoneUserQueryHandler(IUserRepository userRepository,
                IMapper mapper)
            {
                _userRepository = userRepository;
                _mapper = mapper;
            }

            public async Task<AccountModel> Handle(CheckExistPhoneUserQuery query, CancellationToken cancellationToken)
            {
                var entity = await _userRepository.GetOne(filter: a => a.Phone.Trim().Equals(query.Phone.Trim())
                    && a.Status != Convert.ToInt32(AppEnums.UserStatus.Removed)
                    && (!query.ExcludeUserId.HasValue || a.Id != query.ExcludeUserId.Value));

                if (entity != null)
                {
                    throw new BadHttpRequestException($"Phone number {entity.Phone} is already registered");
                }

                var account = _mapper.Map<AccountModel>(entity);

                return account;
            }
        }
    }
}