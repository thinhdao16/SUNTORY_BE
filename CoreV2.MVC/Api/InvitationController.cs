using Asp.Versioning;
using CoreV2.Application.Features.Invitation.Commands;
using CoreV2.Application.Helpers;
using CoreV2.Domain.Constants;
using CoreV2.Domain.Models.Auth;
using CoreV2.Domain.Models.Common;
using CoreV2.Domain.Models.Member;
using CoreV2.MVC.Filters;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

// For more information on enabling Web API for empty projects, visit https://go.microsoft.com/fwlink/?LinkID=397860

namespace CoreV2.MVC.Api
{
    [ControllerName("invitation")]
    public class InvitationController : BaseV1Controller
    {
        [Authorize]
        [HttpPost("create")]
        [TypeFilter(typeof(OwnerOrganizationAuthorizationFilter))]
        public async Task<ActionResult> Create([FromBody] CreateInvitationCommand command, CancellationToken cancellationToken)
        {
            await Mediator.Send(command, cancellationToken);

            return Ok(new Response<MemberModel>(AppEnums.ResponseResult.SUCCESS));
        }

        [HttpPost("accept-invitation")]
        public async Task<ActionResult> AcceptConfirm([FromBody] AcceptInvitationCommand command, CancellationToken cancellationToken)
        {
            //_logger.LogInformation($"AcceptConfirm Input: {JsonConvert.SerializeObject(command)}");

            if (string.IsNullOrEmpty(command.HashCode))
            {
                throw new Exception("Please input HashCode to accept");
            }

            command.IPAddress = DetectIpAddress();

            var authentication = await Mediator.Send(command, cancellationToken);

            if (string.IsNullOrEmpty(command.ReturnUrl))
            {
                return Ok(new Response<AuthenticationModel>(AppEnums.ResponseResult.SUCCESS)
                {
                    Data = authentication,
                });
            }
            else
            {
                command.ReturnUrl = command.ReturnUrl.AddQuery(new Dictionary<string, string>
                {
                    { "token", authentication.Token },
                    { "refreshToken", authentication.RefreshToken },
                });

                return RedirectPermanent(command.ReturnUrl);
            }
        }
    }
}

