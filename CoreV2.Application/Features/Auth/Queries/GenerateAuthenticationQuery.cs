using AutoMapper;
using CoreV2.Application.Features.Account.Extensions;
using CoreV2.Application.Helpers;
using CoreV2.Application.Repositories;
using CoreV2.Application.Services;
using CoreV2.Domain.Constants;
using CoreV2.Domain.Entities;
using CoreV2.Domain.Models.Auth;
using MediatR;
using System.IdentityModel.Tokens.Jwt;

namespace CoreV2.Application.Features.Auth.Queries
{
    public class GenerateAuthenticationQuery : IRequest<AuthenticationModel>
    {
        public required User User { get; set; }

        public class GenerateAuthenticationQueryHandler : IRequestHandler<GenerateAuthenticationQuery, AuthenticationModel>
        {
            private readonly ITokenService _tokenService;
            private readonly IOrganizationUserRepository _organizationUserRepository;
            private readonly IMapper _mapper;

            public GenerateAuthenticationQueryHandler(ITokenService tokenService,
                IOrganizationUserRepository organizationUserRepository,
                IMapper mapper)
            {
                _tokenService = tokenService;
                _organizationUserRepository = organizationUserRepository;
                _mapper = mapper;
            }

            public async Task<AuthenticationModel> Handle(GenerateAuthenticationQuery query, CancellationToken cancellationToken)
            {
                var organizationuser = await _organizationUserRepository.GetOne(filter: a =>
                        a.OrganizationId == query.User.DefaultOrganizationId &&
                        a.UserId == query.User.Id &&
                        a.Status == Convert.ToInt32(AppEnums.NormalStatus.Active),
                    cancellationToken: cancellationToken);

                JwtSecurityToken jwtSecurityToken = _tokenService.GenerateAccessToken(
                    query.User.Email,
                    query.User.Id,
                    query.User.Fullname(),
                    query.User.DefaultOrganizationId ?? 0,
                    organizationuser.Role,
                    query.User.Type);

                var token = new JwtSecurityTokenHandler().WriteToken(jwtSecurityToken);

                var authentication = _mapper.Map<User, AuthenticationModel>(query.User);
                authentication.RefreshToken = UtilsHelper.GenerateID();
                authentication.Token = token;
                authentication.OrganizationRole = UtilsHelper.ParseEnum<AppEnums.OrganizationUserRole>(organizationuser.Role);
                authentication.UserType = query.User.Type;

                return authentication;
            }
        }
    }
}

