using AutoMapper;
using CoreV2.Application.Helpers;
using CoreV2.Application.Repositories;
using CoreV2.Domain.Models.Auth;
using MediatR;
using Microsoft.AspNetCore.Http;
using System.ComponentModel.DataAnnotations;

namespace CoreV2.Application.Features.Auth.Queries
{
    public class CheckValidOTPQuery : IRequest<AcceptOTPModel>
    {
        [Required]
        public required string OTP { get; set; }

        [Required]
        public required string Email { get; set; }

        public class CheckValidOTPQueryHandler : IRequestHandler<CheckValidOTPQuery, AcceptOTPModel>
        {
            private readonly IUserOTPRepository _userOTPRepository;
            private readonly IMapper _mapper;

            public CheckValidOTPQueryHandler(IUserOTPRepository userOTPRepository,
                IMapper mapper)
            {
                _userOTPRepository = userOTPRepository;
                _mapper = mapper;
            }

            public async Task<AcceptOTPModel> Handle(CheckValidOTPQuery query, CancellationToken cancellationToken)
            {
                var dateNow = UtilsHelper.DateNow();

                var userotp = await _userOTPRepository.GetOne(filter: a => a.Otp.Equals(query.OTP.Trim())
                    && a.Email.Equals(query.Email.Trim())
                    && a.IsUsed == 0
                    && a.ExpirationDate >= dateNow);

                if (userotp == null)
                {
                    throw new BadHttpRequestException("This OTP is not valid");
                }

                return _mapper.Map<AcceptOTPModel>(userotp);
            }
        }
    }
}

