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
    public class AcceptConfirmCommand : IRequest<AuthenticationModel>
    {
        [Required]
        public required string HashCode { get; set; }

        [JsonIgnore]
        public string? IPAddress { get; set; }

        public class AcceptConfirmCommandHandler : IRequestHandler<AcceptConfirmCommand, AuthenticationModel>
        {
            private readonly IUserHashCodeRepository _userHashCodeRepository;
            private readonly IMediator _mediator;
            private readonly IPublisher _publisher;
            private readonly IUnitOfWork _unitOfWork;

            public AcceptConfirmCommandHandler(IUserHashCodeRepository userHashCodeRepository,
                IMediator mediator,
                IPublisher publisher,
                IUnitOfWork unitOfWork)
            {
                _userHashCodeRepository = userHashCodeRepository;
                _mediator = mediator;
                _publisher = publisher;
                _unitOfWork = unitOfWork;
            }

            public async Task<AuthenticationModel> Handle(AcceptConfirmCommand command, CancellationToken cancellationToken)
            {
                var dateNow = UtilsHelper.DateNow();

                var userhashcode = await _userHashCodeRepository.GetOne(a => a.HashCode.Equals(command.HashCode.Trim())
                        && a.IsUsed == 0
                        && a.ExpirationDate >= dateNow
                        && a.Type == Convert.ToInt32(AppEnums.HashCodeType.Register),
                    includes: a => a.Include(c => c.User)
                        .ThenInclude(c => c.OrganizationUserUsers)
                        .ThenInclude(c => c.Organization));

                if (userhashcode == null)
                {
                    throw new BadHttpRequestException("This confirm link is not valid");
                }

                userhashcode.IsUsed = 1;
                userhashcode.UpdateDate = dateNow;
                userhashcode.UpdateUser = userhashcode.UserId;

                if (userhashcode.User != null)
                {
                    userhashcode.User.Status = Convert.ToInt32(AppEnums.UserStatus.Active);
                    userhashcode.User.UpdateDate = dateNow;
                    userhashcode.User.UpdateUser = userhashcode.UserId;
                }

                _userHashCodeRepository.Update(userhashcode);
                await _unitOfWork.SaveChangesAsync(cancellationToken);

                if (userhashcode.User != null)
                {
                    var authentication = await _mediator.Send(new GenerateAuthenticationQuery
                    {
                        User = userhashcode.User,
                    }, cancellationToken);

                    await _publisher.Publish(new LoginSuccessEvent
                    {
                        Token = authentication.Token,
                        RefreshToken = authentication.RefreshToken,
                        IPAddress = command.IPAddress,
                        UserId = userhashcode.User.Id,
                    }, cancellationToken);

                    return authentication;
                }

                return null;
            }
        }
    }
}

