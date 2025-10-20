using Asp.Versioning;
using CoreV2.Application.Features.Language.Commands;
using CoreV2.Application.Features.Language.Queries;
using CoreV2.Domain.Constants;
using CoreV2.Domain.Models.Common;
using CoreV2.Domain.Models.Language;
using CoreV2.MVC.Filters;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

// For more information on enabling Web API for empty projects, visit https://go.microsoft.com/fwlink/?LinkID=397860

namespace CoreV2.MVC.Api
{
    [Authorize]
    [ControllerName("language")]
    public class LanguageController : BaseV1Controller
    {
        [HttpGet("list")]
        public async Task<ActionResult> GetList([FromQuery] GetListLanguageQuery query, CancellationToken cancellationToken)
        {
            query.UserId = this.UserId;

            var languages = await Mediator.Send(query, cancellationToken);

            return Ok(new Response<List<LanguageListModel>>(AppEnums.ResponseResult.SUCCESS)
            {
                Data = languages,
            });
        }

        [HttpGet("paged")]
        public async Task<ActionResult> GetPagination([FromQuery] GetPaginationLanguageQuery query, CancellationToken cancellationToken)
        {
            query.UserId = this.UserId;

            var paged = await Mediator.Send(query, cancellationToken);

            return Ok(new Response<Paged<List<LanguageListModel>>>(AppEnums.ResponseResult.SUCCESS)
            {
                Data = paged,
            });
        }

        [HttpGet("detail/{id}")]
        public async Task<ActionResult> GetDetail(ulong id, CancellationToken cancellationToken)
        {
            var query = new GetDetailLanguageQuery
            {
                Id = id,
                UserId = this.UserId,
            };

            var language = await Mediator.Send(query, cancellationToken);

            return Ok(new Response<LanguageModel>(AppEnums.ResponseResult.SUCCESS)
            {
                Data = language,
            });
        }

        [HttpGet("generate-code")]
        [TypeFilter(typeof(AdminAuthorizationFilter))]
        public async Task<ActionResult> GenerateCode(CancellationToken cancellationToken)
        {
            var query = new GenerateCodeLanguageQuery
            {
                UserId = this.UserId,
            };

            var code = await Mediator.Send(query, cancellationToken);

            return Ok(new Response<string>(AppEnums.ResponseResult.SUCCESS)
            {
                Data = code,
            });
        }

        [HttpGet("selection")]
        public async Task<ActionResult> GetSelection([FromQuery] GetSelectionLanguageQuery query, CancellationToken cancellationToken)
        {
            query.UserId = this.UserId;

            var languages = await Mediator.Send(query, cancellationToken);

            return Ok(new Response<List<LanguageSelectionModel>>(AppEnums.ResponseResult.SUCCESS)
            {
                Data = languages,
            });
        }

        [HttpPost("create")]
        [TypeFilter(typeof(AdminAuthorizationFilter))]
        public async Task<ActionResult> Create([FromBody] CreateLanguageCommand command, CancellationToken cancellationToken)
        {
            command.UserId = this.UserId;

            var language = await Mediator.Send(command, cancellationToken);

            return Ok(new Response<LanguageModel>(AppEnums.ResponseResult.SUCCESS)
            {
                Data = language,
            });
        }

        [HttpPut("update/{id}")]
        [TypeFilter(typeof(AdminAuthorizationFilter))]
        public async Task<ActionResult> Update([FromBody] UpdateLanguageCommand command, CancellationToken cancellationToken)
        {
            command.UserId = this.UserId;

            var language = await Mediator.Send(command, cancellationToken);

            return Ok(new Response<LanguageModel>(AppEnums.ResponseResult.SUCCESS)
            {
                Data = language,
            });
        }

        [HttpDelete("remove/{id}")]
        [TypeFilter(typeof(AdminAuthorizationFilter))]
        public async Task<ActionResult> Remove(ulong id, CancellationToken cancellationToken)
        {
            var command = new DeleteLanguageCommand
            {
                Id = id,
                UserId = this.UserId,
            };

            await Mediator.Send(command, cancellationToken);

            return Ok(new Response<ulong>(AppEnums.ResponseResult.SUCCESS)
            {
                Data = id,
            });
        }
    }
}

