using AutoMapper;
using CoreV2.Application.Helpers;
using CoreV2.Application.Repositories;
using CoreV2.Application.Repositories.Base;
using CoreV2.Domain.Constants;
using CoreV2.Domain.Entities;
using CoreV2.Domain.Models.Auth;
using MediatR;
using System.ComponentModel.DataAnnotations;

namespace CoreV2.Application.Features.Auth.Commands
{
    public class CreateRefreshTokenCommand : IRequest<RefreshTokenModel>
    {
        [Required]
        public required string Token { get; set; }

        [Required]
        public required string RefreshToken { get; set; }

        [Required]
        public required ulong UserId { get; set; }

        public string? IPAddress { get; set; }

        public class CreateRefreshTokenCommandHandler : IRequestHandler<CreateRefreshTokenCommand, RefreshTokenModel>
        {
            private readonly IRefreshTokenRepository _refreshTokenRepository;
            private readonly IUnitOfWork _unitOfWork;
            private readonly IMapper _mapper;

            public CreateRefreshTokenCommandHandler(IRefreshTokenRepository refreshTokenRepository,
                IUnitOfWork unitOfWork,
                IMapper mapper)
            {
                _refreshTokenRepository = refreshTokenRepository;
                _unitOfWork = unitOfWork;
                _mapper = mapper;
            }

            public async Task<RefreshTokenModel> Handle(CreateRefreshTokenCommand command, CancellationToken cancellationToken)
            {
                var dateNow = UtilsHelper.DateNow();

                var refreshtoken = new RefreshToken
                {
                    Value = command.RefreshToken,
                    Token = command.Token,
                    Expiration = DateTime.UtcNow.AddDays(7),
                    IsUsed = 0,
                    Ipaddress = command.IPAddress,
                    UserId = command.UserId,
                    Status = Convert.ToInt32(AppEnums.NormalStatus.Active),
                    CreateDate = dateNow,
                    CreateUser = command.UserId,
                };

                _refreshTokenRepository.Add(refreshtoken);
                await _unitOfWork.SaveChangesAsync(cancellationToken);

                return _mapper.Map<RefreshTokenModel>(refreshtoken);
            }
        }
    }
}

