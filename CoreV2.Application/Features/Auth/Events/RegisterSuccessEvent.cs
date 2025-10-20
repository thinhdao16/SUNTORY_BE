using CoreV2.Application.Features.Auth.Commands;
using CoreV2.Domain.Constants;
using MediatR;
using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace CoreV2.Application.Features.Auth.Event
{
    public class RegisterSuccessEvent : INotification
    {
        [Required]
        public required ulong UserId { get; set; }

        [Required]
        public required string Email { get; set; }

        [JsonIgnore]
        public required string Firstname { get; set; }

        [JsonIgnore]
        public required string Lastname { get; set; }

        public string? ReturnUrl { get; set; }
        public AppEnums.RegisterType Type { get; set; }

        public class RegisterSuccessNotificationHandler : INotificationHandler<RegisterSuccessEvent>
        {
            private readonly IMediator _mediator;

            public RegisterSuccessNotificationHandler(IMediator mediator)
            {
                _mediator = mediator;
            }

            public async Task Handle(RegisterSuccessEvent notification, CancellationToken cancellationToken)
            {
                if (notification.Type == AppEnums.RegisterType.Confirm)
                {
                    await _mediator.Send(new SendConfirmRegisterCommand
                    {
                        Email = notification.Email,
                        ReturnUrl = notification.ReturnUrl,
                    }, cancellationToken);
                }
                else if (notification.Type == AppEnums.RegisterType.OTP)
                {
                    await _mediator.Send(new SendOTPRegisterCommand
                    {
                        Email = notification.Email,
                    }, cancellationToken);
                }
            }
        }
    }
}

