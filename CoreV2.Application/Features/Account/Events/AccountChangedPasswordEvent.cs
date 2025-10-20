using CoreV2.Application.Features.Auth.Commands;
using MediatR;
using System.ComponentModel.DataAnnotations;

namespace CoreV2.Application.Features.Account.Events
{
    public class AccountChangedPasswordEvent : INotification
    {
        [Required]
        public required string Token { get; set; }

        [Required]
        public required string RefreshToken { get; set; }

        [Required]
        public required ulong UserId { get; set; }

        public string? IPAddress { get; set; }

        public class AccountChangedPasswordEventHandler : INotificationHandler<AccountChangedPasswordEvent>
        {
            private readonly IMediator _mediator;

            public AccountChangedPasswordEventHandler(IMediator mediator)
            {
                _mediator = mediator;
            }

            public async Task Handle(AccountChangedPasswordEvent notification, CancellationToken cancellationToken)
            {
                await _mediator.Send(new CreateRefreshTokenCommand
                {
                    Token = notification.Token,
                    RefreshToken = notification.RefreshToken,
                    IPAddress = notification.IPAddress,
                    UserId = notification.UserId,
                }, cancellationToken);
            }
        }
    }
}

