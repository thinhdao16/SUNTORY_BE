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
using System.Web;

namespace CoreV2.Application.Features.Auth.Commands
{
    public class SendConfirmRegisterCommand : IRequest<UserHashCodeModel>
    {
        [Required]
        public required string Email { get; set; }

        public AppEnums.HashCodeType? Type { get; set; }
        public string? ReturnUrl { get; set; }

        public class SendConfirmRegisterCommandHandler : IRequestHandler<SendConfirmRegisterCommand, UserHashCodeModel>
        {
            private readonly IUserHashCodeRepository _userHashCodeRepository;
            private readonly IHangfireService _hangfireService;
            private readonly IMediator _mediator;
            private readonly Config _config;
            private readonly IUnitOfWork _unitOfWork;
            private readonly IMapper _mapper;

            public SendConfirmRegisterCommandHandler(IUserHashCodeRepository userHashCodeRepository,
                IHangfireService hangfireService,
                IMediator mediator,
                IOptions<Config> config,
                IUnitOfWork unitOfWork,
                IMapper mapper)
            {
                _userHashCodeRepository = userHashCodeRepository;
                _hangfireService = hangfireService;
                _mediator = mediator;
                _config = config.Value;
                _unitOfWork = unitOfWork;
                _mapper = mapper;
            }

            public async Task<UserHashCodeModel> Handle(SendConfirmRegisterCommand command, CancellationToken cancellationToken)
            {
                var account = await _mediator.Send(new CheckValidSenConfirmEmailUserQuery
                {
                    Email = command.Email,
                }, cancellationToken);

                var dateNow = UtilsHelper.DateNow();

                var beforeEntity = await _userHashCodeRepository.GetOne(filter: a => a.Email.Equals(command.Email.Trim())
                        && a.IsUsed == 0
                        && a.ExpirationDate >= dateNow
                        && a.Type == Convert.ToInt32(AppEnums.HashCodeType.Register),
                    cancellationToken: cancellationToken);

                if (beforeEntity != null && beforeEntity.CreateDate != null &&
                    beforeEntity.CreateDate.Value.AddMinutes(2).AddSeconds(3) >= dateNow)
                {
                    throw new BadHttpRequestException("Please check your email. You can request a new confirmation code 2 minutes after the previous one.");
                }

                if (beforeEntity != null)
                {
                    beforeEntity.IsUsed = 1;
                    beforeEntity.UpdateDate = dateNow;
                    beforeEntity.UpdateUser = account.Id;

                    _userHashCodeRepository.Update(beforeEntity);
                }

                var entity = new UserHashCode
                {
                    UserId = account.Id,
                    Email = command.Email.Trim(),
                    Firstname = account.Firstname?.Trim(),
                    Lastname = account.Lastname?.Trim(),
                    HashCode = UtilsHelper.RandomString(50, lowerCase: true),
                    ExpirationDate = dateNow.AddYears(1),
                    IsUsed = 0,
                    Type = Convert.ToInt32(command.Type != null ? command.Type : AppEnums.HashCodeType.Register),
                    CreateUser = account.Id,
                    CreateDate = dateNow,
                };

                _userHashCodeRepository.Add(entity);
                await _unitOfWork.SaveChangesAsync(cancellationToken);

                var userHashCode = _mapper.Map<UserHashCodeModel>(entity);
                var confirmationLink = $"{_config.BaseUrl}/api/v1/Auth/accept-confirm/{userHashCode.HashCode}?";

                if (!string.IsNullOrEmpty(command.ReturnUrl))
                {
                    confirmationLink += $"returnUrl={HttpUtility.UrlEncode(command.ReturnUrl)}";
                }

                var registerEmail = new RegisterEmailModel
                {
                    BrandName = _config.BrandName,
                    BrandEmail = _config.BrandEmail,
                    BrandPhone = _config.BrandPhone,
                    ConfirmationLink = confirmationLink,
                    ReceiverEmail = userHashCode.Email,
                    ReceiverName = userHashCode.Name,
                };

                _hangfireService.EnqueueJob<IEmailSender>(a => a.SendAsync(registerEmail.GenerateEmail(), cancellationToken));

                return userHashCode;
            }
        }
    }
}

