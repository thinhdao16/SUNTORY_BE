using Asp.Versioning;
using CoreV2.Application.Features.ChatBot.Queries;
using CoreV2.Application.Features.ChatBot.Commands;
using CoreV2.Domain.Constants;
using CoreV2.Domain.Models.Chat;
using CoreV2.Domain.Models.Common;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using CoreV2.Domain.Models.Organization;

namespace CoreV2.MVC.Api
{
    [Authorize]
    [ControllerName("chat")]
    public class ChatBotController : BaseV1Controller
    {
        private readonly IMediator _mediator;

        public ChatBotController(IHttpClientFactory httpClientFactory,
            IMediator mediator)
        {
            _mediator = mediator;
        }

        [HttpGet("user-chats-by-topic")]
        public async Task<ActionResult> GetListChatUserByTopic([FromQuery] int? topic, [FromQuery] string? keyword, CancellationToken cancellationToken)
        {
            var query = new GetListChatUserByTopicQuery
            {
                UserId = this.UserId,
                Topic = topic,
                Keyword = keyword
            };

            var chatParticipants = await Mediator.Send(query, cancellationToken);

            return Ok(new Response<List<ChatInfoModel>>(AppEnums.ResponseResult.SUCCESS)
            {
                Data = chatParticipants,
            });
        }

        [HttpGet("messages")]
        public async Task<ActionResult> GetChatMessagesByChatCode([FromQuery] GetChatMessagesByChatCodeQuery query, CancellationToken cancellationToken)
        {
            var result = await Mediator.Send(query, cancellationToken);

            if (result == null)
            {
                return NotFound(new Response<object>(AppEnums.ResponseResult.ERROR)
                {
                    Message = "Chat does not exist or you do not have access"
                });
            }

            return Ok(new Response<Paged<List<ChatMessageListModel>>>(AppEnums.ResponseResult.SUCCESS)
            {
                Data = result,
            });
        }

        [HttpPost("test-message")]
        public async Task<ActionResult> TestMessage([FromBody] TestMessageCommand command, CancellationToken cancellationToken)
        {
            var data = await Mediator.Send(command, cancellationToken);

            return Ok(new Response<object>(AppEnums.ResponseResult.SUCCESS)
            {
                Data = data,
            });
        }

        [HttpPost("test-message-stream")]
        public async Task<ActionResult> TestMessageStream([FromBody] TestMessageStreamCommand command, CancellationToken cancellationToken)
        {
            var data = await Mediator.Send(command, cancellationToken);

            return Ok(new Response<object>(AppEnums.ResponseResult.SUCCESS)
            {
                Data = data,
                Message = "Message stream started successfully"
            });
        }

        [HttpPost("upload-file")]
        public async Task<IActionResult> CreateFile([FromForm] UploadFileChatCommand command)
        {
            command.UserId = this.UserId;

            var medium = await Mediator.Send(command);

            return Ok(new Response<List<MediaChatModel>>(AppEnums.ResponseResult.SUCCESS)
            {
                Data = medium,
            });
        }

        [HttpPost("create")]
        public async Task<ActionResult> CreateChat([FromBody] CreateChatCommand command, CancellationToken cancellationToken)
        {
            var result = await Mediator.Send(command, cancellationToken);

            return Ok(new Response<CreateChatResponseModel>(AppEnums.ResponseResult.SUCCESS)
            {
                Data = result,
                Message = "Chat created successfully"
            });
        }

        [HttpPost("create-stream")]
        public async Task<ActionResult> CreateStreamChat([FromBody] CreateStreamChatCommand command, CancellationToken cancellationToken)
        {
            var result = await Mediator.Send(command, cancellationToken);

            return Ok(new Response<CreateChatResponseModel>(AppEnums.ResponseResult.SUCCESS)
            {
                Data = result,
                Message = "Stream chat created successfully"
            });
        }

        [HttpGet("message/{code}")]
        public async Task<ActionResult> GetChatMessageByCode(string code, CancellationToken cancellationToken)
        {
            var query = new GetChatMessageByCodeQuery
            {
                Code = code,
                UserId = this.UserId
            };

            var result = await Mediator.Send(query, cancellationToken);

            if (result == null)
            {
                return NotFound(new Response<object>(AppEnums.ResponseResult.ERROR)
                {
                    Message = "The message does not exist or you do not have access."
                });
            }

            return Ok(new Response<ChatMessageListModel>(AppEnums.ResponseResult.SUCCESS)
            {
                Data = result,
                Message = "Get message information successfully"
            });
        }

        [HttpGet("history")]
        public async Task<ActionResult> GetChatHistory([FromQuery] int? topic, CancellationToken cancellationToken)
        {
            var query = new GetChatHistoryQuery
            {
                UserId = this.UserId,
                Topic = topic
            };

            var chatHistories = await Mediator.Send(query, cancellationToken);

            return Ok(new Response<List<ChatHistoryModel>>(AppEnums.ResponseResult.SUCCESS)
            {
                Data = chatHistories,
                Message = "Latest chat history for each topic retrieved successfully"
            });
        }
    }
}

