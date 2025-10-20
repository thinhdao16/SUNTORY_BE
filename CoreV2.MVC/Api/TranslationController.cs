using Asp.Versioning;
using CoreV2.Application.Features.TranslationLanguage.Queries;
using CoreV2.Application.Features.TranslationHistory.Queries;
using CoreV2.Application.Features.TranslationHistory.Commands;
using CoreV2.Domain.Constants;
using CoreV2.Domain.Models.Common;
using CoreV2.Domain.Models.Translation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CoreV2.MVC.Api
{
    [Authorize]
    [ControllerName("translation")]
    public class TranslationController : BaseV1Controller
    {
        [AllowAnonymous]
        [HttpGet("translation-languages")]
        public async Task<ActionResult> GetTranslationLanguages([FromQuery] GetListTranslationLanguageQuery query, CancellationToken cancellationToken)
        {
            var translationLanguages = await Mediator.Send(query, cancellationToken);

            return Ok(new Response<List<TranslationLanguageListModel>>(AppEnums.ResponseResult.SUCCESS)
            {
                Data = translationLanguages,
            });
        }

        [HttpGet("history")]
        public async Task<ActionResult> GetTranslationHistory([FromQuery] GetPaginationTranslationHistoryQuery query, CancellationToken cancellationToken)
        {
            query.UserId = UserId;
            var translationHistory = await Mediator.Send(query, cancellationToken);

            return Ok(new Response<Paged<List<TranslationHistoryListModel>>>(AppEnums.ResponseResult.SUCCESS)
            {
                Data = translationHistory,
            });
        }

        [HttpGet("history/{id}")]
        public async Task<ActionResult> GetTranslationHistoryById(ulong id, CancellationToken cancellationToken)
        {
            var query = new GetTranslationHistoryByIdQuery
            {
                Id = id,
                UserId = UserId
            };

            var translationHistory = await Mediator.Send(query, cancellationToken);

            if (translationHistory == null)
            {
                return NotFound(new Response<object>(AppEnums.ResponseResult.ERROR)
                {
                    Message = "Translation history not found or you don't have permission to access it"
                });
            }

            return Ok(new Response<TranslationHistoryListModel>(AppEnums.ResponseResult.SUCCESS)
            {
                Data = translationHistory,
            });
        }

        [HttpPost("create")]
        public async Task<ActionResult> CreateTranslationHistory([FromBody] CreateTranslationHistoryCommand command, CancellationToken cancellationToken)
        {
            command.UserId = UserId;
            var translationHistory = await Mediator.Send(command, cancellationToken);

            return Ok(new Response<TranslationHistoryListModel>(AppEnums.ResponseResult.SUCCESS)
            {
                Data = translationHistory,
            });
        }

        [HttpPost("chat")]
        public async Task<ActionResult> CreateTranslationChat([FromBody] CreateTranslationChatCommand command, CancellationToken cancellationToken)
        {
            command.UserId = UserId;
            var translationHistory = await Mediator.Send(command, cancellationToken);

            return Ok(new Response<TranslationChatModel>(AppEnums.ResponseResult.SUCCESS)
            {
                Data = translationHistory,
            });
        }

        [HttpDelete("{id}")]
        public async Task<ActionResult> DeleteTranslationHistory(ulong id, CancellationToken cancellationToken)
        {
            var command = new DeleteTranslationHistoryCommand
            {
                Id = id,
                UserId = UserId
            };

            var result = await Mediator.Send(command, cancellationToken);

            return Ok(result);
        }

        [HttpDelete("all")]
        public async Task<ActionResult> DeleteAllTranslationHistory(CancellationToken cancellationToken)
        {
            var command = new DeleteAllTranslationHistoryCommand
            {
                UserId = UserId
            };

            var result = await Mediator.Send(command, cancellationToken);

            return Ok(result);
        }
    }
} 