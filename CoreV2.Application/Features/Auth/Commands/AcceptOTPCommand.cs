using AutoMapper;
using CoreV2.Application.Features.Auth.Event;
using CoreV2.Application.Features.Auth.Queries;
using CoreV2.Application.Helpers;
using CoreV2.Application.Repositories;
using CoreV2.Application.Repositories.Base;
using CoreV2.Domain.Constants;
using CoreV2.Domain.Models.Auth;
using MediatR;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace CoreV2.Application.Features.Auth.Commands
{
    public class AcceptOTPCommand : IRequest<AcceptOTPModel>
    {
        [Required]
        public required string OTP { get; set; }

        [Required]
        public required string Email { get; set; }

        [JsonIgnore]
        public string? IPAddress { get; set; }

        public class AcceptOTPCommandHandler : IRequestHandler<AcceptOTPCommand, AcceptOTPModel>
        {
            private readonly IUserOTPRepository _userOTPRepository;
            private readonly IMediator _mediator;
            private readonly IPublisher _publisher;
            private readonly IUnitOfWork _unitOfWork;
            private readonly IMapper _mapper;

            public AcceptOTPCommandHandler(IUserOTPRepository userOTPRepository,
                IMediator mediator,
                IPublisher publisher,
                IUnitOfWork unitOfWork,
                IMapper mapper)
            {
                _userOTPRepository = userOTPRepository;
                _mediator = mediator;
                _publisher = publisher;
                _unitOfWork = unitOfWork;
                _mapper = mapper;
            }

            public async Task<AcceptOTPModel> Handle(AcceptOTPCommand command, CancellationToken cancellationToken)
            {
                var dateNow = UtilsHelper.DateNow();

                var userotp = await _userOTPRepository.GetOne(a =>
                        a.Email.Equals(command.Email.Trim())
                        && a.IsUsed == 0
                        && a.ExpirationDate >= dateNow,
                    orderBy: o => o.OrderByDescending(x => x.CreateDate),
                    includes: a => a.Include(c => c.User)
                        .ThenInclude(c => c.OrganizationUserUsers)
                        .ThenInclude(c => c.Organization));

                if (userotp == null)
                {
                    throw new BadHttpRequestException("This OTP is not valid");
                }

                if (!userotp.Otp.Equals(command.OTP.Trim()))
                {
                    throw new BadHttpRequestException("This OTP is not valid");
                }

                userotp.IsUsed = 1;
                userotp.UpdateDate = dateNow;
                userotp.UpdateUser = userotp.UserId;

                if (userotp.Type == Convert.ToInt32(AppEnums.HashCodeType.Register))
                {
                    userotp.User.Status = Convert.ToInt32(AppEnums.UserStatus.Active);
                    userotp.User.UpdateDate = dateNow;
                    userotp.User.UpdateUser = userotp.UserId;
                }

                _userOTPRepository.Update(userotp);
                await _unitOfWork.SaveChangesAsync(cancellationToken);

                var acceptOTP = _mapper.Map<AcceptOTPModel>(userotp);

                if (userotp.Type == Convert.ToInt32(AppEnums.HashCodeType.Register))
                {
                    var authentication = await _mediator.Send(new GenerateAuthenticationQuery
                    {
                        User = userotp.User,
                    }, cancellationToken);

                    await _publisher.Publish(new LoginSuccessEvent
                    {
                        Token = authentication.Token,
                        RefreshToken = authentication.RefreshToken,
                        IPAddress = command.IPAddress,
                        UserId = userotp.User.Id,
                    }, cancellationToken);

                    acceptOTP.Authentication = authentication;
                }

                return acceptOTP;
            }
        }
    }
}

