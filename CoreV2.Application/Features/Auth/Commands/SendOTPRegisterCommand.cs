using AutoMapper;
using CoreV2.Application.Features.Account.Queries;
using CoreV2.Application.Features.Auth.Extensions;
using CoreV2.Application.Helpers;
using CoreV2.Application.Repositories;
using CoreV2.Application.Repositories.Base;
using CoreV2.Application.Services;
using CoreV2.Domain.Constants;
using CoreV2.Domain.Entities;
using CoreV2.Domain.Models.Account;
using CoreV2.Domain.Models.Auth;
using CoreV2.Domain.Models.Common;
using MediatR;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Options;
using System.ComponentModel.DataAnnotations;

namespace CoreV2.Application.Features.Auth.Commands
{
    public class SendOTPRegisterCommand : IRequest<UserOTPModel>
    {
        [Required]
        public required string Email { get; set; }
        public bool? IsForce { get; set; }

        public class SendOTPRegisterCommandHandler : IRequestHandler<SendOTPRegisterCommand, UserOTPModel>
        {
            private readonly IUserOTPRepository _userOTPRepository;
            private readonly IHangfireService _hangfireService;
            private readonly IMediator _mediator;
            private readonly Config _config;
            private readonly IUnitOfWork _unitOfWork;
            private readonly IMapper _mapper;

            public SendOTPRegisterCommandHandler(IUserOTPRepository userOTPRepository,
                IHangfireService hangfireService,
                IMediator mediator,
                IOptions<Config> config,
                IUnitOfWork unitOfWork,
                IMapper mapper)
            {
                _userOTPRepository = userOTPRepository;
                _hangfireService = hangfireService;
                _mediator = mediator;
                _config = config.Value;
                _unitOfWork = unitOfWork;
                _mapper = mapper;
            }

            public async Task<UserOTPModel> Handle(SendOTPRegisterCommand command, CancellationToken cancellationToken)
            {
                var account = await _mediator.Send(new CheckValidSendOTPEmailUserQuery
                {
                    Email = command.Email,
                }, cancellationToken);

                var dateNow = UtilsHelper.DateNow();

                var beforeEntity = await _userOTPRepository.GetOne(filter: a => a.Email.Equals(command.Email.Trim())
                    && a.IsUsed == 0
                    && a.ExpirationDate >= dateNow
                    && a.Type == Convert.ToInt32(AppEnums.HashCodeType.Register));

                if (beforeEntity != null && (command.IsForce == null || command.IsForce == false))
                {
                    throw new BadHttpRequestException("Please check email, because the previous OTP is valid");
                }

                var entity = new UserOtp
                {
                    UserId = account.Id,
                    Email = command.Email.Trim(),
                    Firstname = account.Firstname?.Trim(),
                    Lastname = account.Lastname?.Trim(),
                    Otp = UtilsHelper.RandomNumber(100000, 1000000).ToString(),
                    ExpirationDate = dateNow.AddMinutes(2).AddSeconds(3),
                    IsUsed = 0,
                    Type = Convert.ToInt32(AppEnums.HashCodeType.Register),
                    CreateUser = account.Id,
                    CreateDate = dateNow,
                };

                _userOTPRepository.Add(entity);
                await _unitOfWork.SaveChangesAsync(cancellationToken);

                var userOTP = _mapper.Map<UserOTPModel>(entity);

                var registerOTPEmail = new RegisterOTPEmailModel
                {
                    BrandName = _config.BrandName,
                    BrandEmail = _config.BrandEmail,
                    BrandPhone = _config.BrandPhone,
                    OTP = userOTP.OTP,
                    ReceiverEmail = userOTP.Email,
                    ReceiverName = userOTP.Name,
                };

                _hangfireService.EnqueueJob<IEmailSender>(a => a.SendAsync(registerOTPEmail.GenerateEmail(), cancellationToken));

                return userOTP;
            }
        }
    }
}

