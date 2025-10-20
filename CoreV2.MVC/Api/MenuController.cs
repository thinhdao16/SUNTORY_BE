using Asp.Versioning;
using Microsoft.AspNetCore.Mvc;
using CoreV2.Application.Features.MenuTranslation.Commands;
using CoreV2.Domain.Constants;
using CoreV2.Domain.Models.Common;
using CoreV2.Application.Features.MenuTranslation.Queries;
using Microsoft.AspNetCore.Authorization;
using CoreV2.Domain.Models.MenuTranslation;

namespace CoreV2.MVC.Api
{
    [Authorize]
    [ControllerName("menu-translation")]
    public class MenuController : BaseV1Controller
    {
        [HttpGet("list-translation")]
        public async Task<ActionResult> ListTranslation([FromQuery] LoadListTranslationHistoryQuery query, CancellationToken cancellationToken)
        {
            query.UserId = this.UserId;
            var result = await Mediator.Send(query, cancellationToken);
            return Ok(new Response<Paged<List<MenuTranslationHistoryModel>>>(AppEnums.ResponseResult.SUCCESS)
            {
                Data = result
            });
        }

        [HttpPost("create-translation")]
        public async Task<ActionResult> CreateTranslation([FromForm] CreateTranslationHistoryCommand command, CancellationToken cancellationToken)
        {
            command.UserId = this.UserId;
            var result = await Mediator.Send(command, cancellationToken);return Ok(new Response<MenuTranslationHistoryModel>(AppEnums.ResponseResult.SUCCESS)
            {
                Data = result
            });
        }

        [HttpDelete("delete-translation")]
        public async Task<ActionResult> DeleteTranslation([FromQuery] DeleteTranslationHistoryCommand command, CancellationToken cancellationToken)
        {
            command.UserId = this.UserId;
            var result = await Mediator.Send(command, cancellationToken);
            return Ok(new Response<bool>(AppEnums.ResponseResult.SUCCESS)
            {
                Data = result
            });
        }
    }
}