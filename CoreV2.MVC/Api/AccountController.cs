using Asp.Versioning;
using CoreV2.Application.Features.Account.Commands;
using CoreV2.Application.Features.Account.Queries;
using CoreV2.Application.Features.Media.Commands;
using CoreV2.Application.Features.Organization.Commands;
using CoreV2.Domain.Constants;
using CoreV2.Domain.Models.Account;
using CoreV2.Domain.Models.Auth;
using CoreV2.Domain.Models.Common;
using CoreV2.Domain.Models.Organization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CoreV2.MVC.Api
{
    [Authorize]
    [ControllerName("account")]
    public class AccountController : BaseV1Controller
    {
        [HttpGet("get-info")]
        public async Task<ActionResult> GetInfo(CancellationToken cancellationToken)
        {
            var query = new GetInfoAccountQuery
            {
                UserId = UserId
            };

            var authentication = await Mediator.Send(query, cancellationToken);

            return Ok(new Response<AuthenticationModel>(AppEnums.ResponseResult.SUCCESS)
            {
                Data = authentication,
            });
        }

        [HttpPost("update-info")]
        public async Task<ActionResult> UpdateInfo([FromBody] UpdateInfoAccountCommand command, CancellationToken cancellationToken)
        {
            command.UserId = UserId;
            command.OrganizationId = OrganizationId;
            command.OrganizationUserRole = OrganizationUserRole;

            var authentication = await Mediator.Send(command, cancellationToken);

            return Ok(new Response<AuthenticationModel>(AppEnums.ResponseResult.SUCCESS)
            {
                Data = authentication,
            });
        }

        [HttpPost("change-password")]
        public async Task<ActionResult> ChangePassword([FromBody] ChangePasswordAccountCommand command, CancellationToken cancellationToken)
        {
            var authentication = await Mediator.Send(command, cancellationToken);

            return Ok(new Response<AuthenticationModel>(AppEnums.ResponseResult.SUCCESS)
            {
                Data = authentication,
            });
        }

        [HttpPost("update-account-v2")]
        public async Task<IActionResult> UpdateAccount([FromForm] UpdateAccountInfomation_V2_Command command)
        {
            var user = await Mediator.Send(command);

            return Ok(new Response<AuthenticationModel>(AppEnums.ResponseResult.SUCCESS)
            {
                Data = user,
            });
        }

        [AllowAnonymous]
        [HttpPost("upload-avatar")]
        public async Task<IActionResult> CreateLogo([FromForm] CreateAvatarCommand command)
        {
            var medium = await Mediator.Send(command);

            return Ok(new Response<List<MediaOrganizationModel>>(AppEnums.ResponseResult.SUCCESS)
            {
                Data = medium,
            });
        }

        [AllowAnonymous]
        [HttpPost("upload-health-documents")]
        public async Task<IActionResult> CreateHealthDocuments([FromForm] CreateHealthDocumentsCommand command)
        {
            var medium = await Mediator.Send(command);

            return Ok(new Response<List<MediaOrganizationModel>>(AppEnums.ResponseResult.SUCCESS)
            {
                Data = medium,
            });
        }

        [HttpPost("update-account-v3")]
        public async Task<ActionResult> UpdateAccountV3([FromBody] UpdateAccountV3Command command, CancellationToken cancellationToken)
        {
            command.UserId = UserId;

            var authentication = await Mediator.Send(command, cancellationToken);

            return Ok(new Response<AccountModel>(AppEnums.ResponseResult.SUCCESS)
            {
                Data = authentication,
            });
        }

        [HttpPost("update-account-simple")]
        public async Task<ActionResult> UpdateAccountSimple([FromBody] UpdateAccountSimpleCommand command, CancellationToken cancellationToken)
        {
            command.UserId = UserId;

            var result = await Mediator.Send(command, cancellationToken);

            return Ok(new Response<AccountModel>(AppEnums.ResponseResult.SUCCESS)
            {
                Data = result,
            });
        }

        [HttpPost("update-health-condition-v1")]
        public async Task<ActionResult> UpdateHealthConditionV1([FromBody] UpdateHealthConditionV1Command command, CancellationToken cancellationToken)
        {
            command.UserId = UserId;

            var result = await Mediator.Send(command, cancellationToken);
            return Ok(new Response<bool>(AppEnums.ResponseResult.SUCCESS)
            {
                Data = result,
            });
        }
    }
}

