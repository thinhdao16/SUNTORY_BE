using Asp.Versioning;
using AutoMapper;
using CoreV2.Application.Features.Friendship.Commands;
using CoreV2.Application.Features.Friendship.Queries;
using CoreV2.Domain.Constants;
using CoreV2.Domain.Models.Chat;
using CoreV2.Domain.Models.Common;
using CoreV2.Domain.Models.User;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CoreV2.MVC.Api
{
    [Authorize]
    [ControllerName("friendship")]
    public class FriendshipController : BaseV1Controller
    {
        private readonly IMapper _mapper;

        public FriendshipController(IMapper mapper)
        {
            _mapper = mapper;
        }

        [HttpGet("users")]
        public async Task<ActionResult> GetUsers([FromQuery] GetPaginationUserQuery query, CancellationToken cancellationToken)
        {
            var paged = await Mediator.Send(query, cancellationToken);

            return Ok(new Response<Paged<List<UserListModel>>>(AppEnums.ResponseResult.SUCCESS)
            {
                Data = paged,
            });
        }

        [HttpGet("friends")]
        public async Task<ActionResult> GetUserFriends([FromQuery] GetUserFriendsQuery query, CancellationToken cancellationToken)
        {
            var friends = await Mediator.Send(query, cancellationToken);

            return Ok(new Response<Paged<List<UserListModel>>>(AppEnums.ResponseResult.SUCCESS)
            {
                Data = friends
            });
        }

        [HttpPost("send-request")]
        public async Task<ActionResult> SendFriendRequest([FromBody] SendFriendRequestCommand command, CancellationToken cancellationToken)
        {
            var result = await Mediator.Send(command, cancellationToken);

            return Ok(result);
        }
        
        [HttpPost("cancel-request")]
        public async Task<ActionResult> CancelFriendRequest([FromBody] CancelFriendRequestCommand command, CancellationToken cancellationToken)
        {
            var result = await Mediator.Send(command, cancellationToken);

            return Ok(result);
        }

        [HttpPost("send-request-by-code")]
        public async Task<ActionResult> SendFriendRequestByCode([FromBody] SendFriendRequestByCodeCommand command, CancellationToken cancellationToken)
        {
            var result = await Mediator.Send(command, cancellationToken);

            return Ok(result);
        }

        [HttpGet("sent-requests")]
        public async Task<ActionResult> GetSentFriendRequests([FromQuery] GetSentFriendRequestsQuery query, CancellationToken cancellationToken)
        {
            var paged = await Mediator.Send(query, cancellationToken);

            return Ok(new Response<Paged<List<FriendRequestListModel>>>(AppEnums.ResponseResult.SUCCESS)
            {
                Data = paged,
            });
        }

        [HttpGet("received-requests")]
        public async Task<ActionResult> GetReceivedFriendRequests([FromQuery] GetReceivedFriendRequestsQuery query, CancellationToken cancellationToken)
        {
            var paged = await Mediator.Send(query, cancellationToken);

            return Ok(new Response<Paged<List<FriendRequestListModel>>>(AppEnums.ResponseResult.SUCCESS)
            {
                Data = paged,
            });
        }

        [HttpPost("accept-request")]
        public async Task<ActionResult> AcceptFriendRequest([FromBody] AcceptFriendRequestCommand command, CancellationToken cancellationToken)
        {
            var result = await Mediator.Send(command, cancellationToken);

            return Ok(result);
        }

        [HttpPost("reject-request")]
        public async Task<ActionResult> RejectFriendRequest([FromBody] RejectFriendRequestCommand command, CancellationToken cancellationToken)
        {
            var result = await Mediator.Send(command, cancellationToken);

            return Ok(result);
        }

        [HttpPost("unfriend")]
        public async Task<ActionResult> Unfriend([FromBody] UnfriendCommand command, CancellationToken cancellationToken)
        {
            var result = await Mediator.Send(command, cancellationToken);

            return Ok(result);
        }
    }
} 