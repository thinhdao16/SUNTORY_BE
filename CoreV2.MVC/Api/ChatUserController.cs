using Asp.Versioning;
using CoreV2.Application.Features.ChatUser.Commands;
using CoreV2.Application.Features.ChatUser.Queries;
using CoreV2.Application.Features.Friendship.Queries;
using CoreV2.Domain.Constants;
using CoreV2.Domain.Models.Chat;
using CoreV2.Domain.Models.Common;
using CoreV2.Domain.Models.User;
using CoreV2.MVC.Hubs;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.SignalR;


namespace CoreV2.MVC.Api
{
    [Authorize]
    [ControllerName("chat-user")]
    public class ChatUserController : BaseV1Controller
    {
        private readonly IMediator _mediator;
        private readonly IHubContext<ChatHub> _hubContext;

        public ChatUserController(IMediator mediator, IHubContext<ChatHub> hubContext)
        {
            _mediator = mediator;
            _hubContext = hubContext;
        }

        [HttpGet("chatrooms")]
        public async Task<ActionResult> GetPaginationUserChatRooms([FromQuery] GetPaginationUserChatInfoQuery query, CancellationToken cancellationToken)
        {
            query.UserId = this.UserId;
            
            var result = await Mediator.Send(query, cancellationToken);

            return Ok(new Response<Paged<List<ChatHistoryModel>>>(AppEnums.ResponseResult.SUCCESS)
            {
                Data = result,
                Message = "Get pagination user chat rooms successfully"
            });
        }

        [HttpGet("chatroom/{code}")]
        public async Task<ActionResult> GetChatInfoByCode(string code, CancellationToken cancellationToken)
        {
            try
            {
                var query = new GetChatInfoByCodeQuery
                {
                    ChatCode = code,
                    UserId = this.UserId
                };
                
                var result = await Mediator.Send(query, cancellationToken);
                
                if (result == null)
                {
                    return NotFound(new Response<object>(AppEnums.ResponseResult.ERROR)
                    {
                        Message = "Chat room not found or you do not have access"
                    });
                }

                return Ok(new Response<ChatInfoDetailModel>(AppEnums.ResponseResult.SUCCESS)
                {
                    Data = result,
                    Message = "Get chat room information successfully"
                });
            }
            catch (Exception ex)
            {
                return BadRequest(new Response<object>(AppEnums.ResponseResult.ERROR)
                {
                    Message = ex.Message
                });
            }
        }

        [HttpPost("chatroom/create")]
        public async Task<ActionResult> CreateGroupChat([FromBody] CreateGroupChatCommand command, CancellationToken cancellationToken)
        {
            try
            {
                command.UserId = this.UserId;
                var result = await Mediator.Send(command, cancellationToken);
                
                if (result == null)
                {
                    return BadRequest(new Response<object>(AppEnums.ResponseResult.ERROR)
                    {
                        Message = "Failed to create group chat"
                    });
                }

                return Ok(new Response<CreateGroupChatResponseModel>(AppEnums.ResponseResult.SUCCESS)
                {
                    Data = result,
                    Message = "Group chat created successfully"
                });
            }
            catch (Exception ex)
            {
                return BadRequest(new Response<object>(AppEnums.ResponseResult.ERROR)
                {
                    Message = ex.Message
                });
            }
        }

        [HttpPost("chatroom/create-anonymous")]
        public async Task<ActionResult> CreateUserVsUserChat([FromBody] CreateUserVsUserChatCommand command, CancellationToken cancellationToken)
        {
            try
            {
                command.UserId = this.UserId;
                var result = await Mediator.Send(command, cancellationToken);
                
                if (result == null)
                {
                    return BadRequest(new Response<object>(AppEnums.ResponseResult.ERROR)
                    {
                        Message = "Failed to create user vs user chat"
                    });
                }

                var message = result.IsNewChat 
                    ? "User vs user chat created successfully" 
                    : "User vs user chat already exists";

                return Ok(new Response<CreateUserVsUserChatResponseModel>(AppEnums.ResponseResult.SUCCESS)
                {
                    Data = result,
                    Message = message
                });
            }
            catch (Exception ex)
            {
                return BadRequest(new Response<object>(AppEnums.ResponseResult.ERROR)
                {
                    Message = ex.Message
                });
            }
        }

        [HttpPut("chatroom/update")]
        public async Task<ActionResult> UpdateGroupChat([FromBody] UpdateGroupChatCommand command, CancellationToken cancellationToken)
        {
            try
            {
                command.UserId = this.UserId;
                var result = await Mediator.Send(command, cancellationToken);
                
                if (result == null)
                {
                    return BadRequest(new Response<object>(AppEnums.ResponseResult.ERROR)
                    {
                        Message = "Failed to update group chat"
                    });
                }

                return Ok(new Response<UpdateGroupChatResponseModel>(AppEnums.ResponseResult.SUCCESS)
                {
                    Data = result,
                    Message = "Group chat updated successfully"
                });
            }
            catch (Exception ex)
            {
                return BadRequest(new Response<object>(AppEnums.ResponseResult.ERROR)
                {
                    Message = ex.Message
                });
            }
        }

        [HttpPost("chatroom/leave")]
        public async Task<ActionResult> LeaveGroupChat([FromBody] LeaveGroupChatCommand command, CancellationToken cancellationToken)
        {
            try
            {
                command.UserId = this.UserId;
                var result = await Mediator.Send(command, cancellationToken);
                
                if (result == null)
                {
                    return BadRequest(new Response<object>(AppEnums.ResponseResult.ERROR)
                    {
                        Message = "Failed to leave group chat"
                    });
                }

                return Ok(new Response<LeaveGroupChatResponseModel>(AppEnums.ResponseResult.SUCCESS)
                {
                    Data = result,
                    Message = result.Message
                });
            }
            catch (Exception ex)
            {
                return BadRequest(new Response<object>(AppEnums.ResponseResult.ERROR)
                {
                    Message = ex.Message
                });
            }
        }

        [HttpDelete("chatroom/remove")]
        public async Task<ActionResult> RemoveGroupChat([FromBody] RemoveGroupChatCommand command, CancellationToken cancellationToken)
        {
            try
            {
                command.UserId = this.UserId;
                var result = await Mediator.Send(command, cancellationToken);
                
                if (result == null)
                {
                    return BadRequest(new Response<object>(AppEnums.ResponseResult.ERROR)
                    {
                        Message = "Failed to remove group chat"
                    });
                }

                return Ok(new Response<RemoveGroupChatResponseModel>(AppEnums.ResponseResult.SUCCESS)
                {
                    Data = result,
                    Message = result.Message
                });
            }
            catch (Exception ex)
            {
                return BadRequest(new Response<object>(AppEnums.ResponseResult.ERROR)
                {
                    Message = ex.Message
                });
            }
        }

        [HttpPost("chatroom/member/add")]
        public async Task<ActionResult> AddMemberToGroup([FromBody] AddMemberToGroupCommand command, CancellationToken cancellationToken)
        {
            try
            {
                command.UserId = this.UserId;
                var result = await Mediator.Send(command, cancellationToken);
                
                if (result == null)
                {
                    return BadRequest(new Response<object>(AppEnums.ResponseResult.ERROR)
                    {
                        Message = "Failed to add members to group chat"
                    });
                }

                return Ok(new Response<AddMemberToGroupResponseModel>(AppEnums.ResponseResult.SUCCESS)
                {
                    Data = result,
                    Message = $"Successfully added {result.AddedUserIds.Count} member(s) to group chat"
                });
            }
            catch (Exception ex)
            {
                return BadRequest(new Response<object>(AppEnums.ResponseResult.ERROR)
                {
                    Message = ex.Message
                });
            }
        }

        [HttpPost("chatroom/member/remove")]
        public async Task<ActionResult> RemoveMemberToGroup([FromBody] RemoveMemberToGroupCommand command, CancellationToken cancellationToken)
        {
            try
            {
                command.UserId = this.UserId;
                var result = await Mediator.Send(command, cancellationToken);
                
                if (result == null)
                {
                    return BadRequest(new Response<object>(AppEnums.ResponseResult.ERROR)
                    {
                        Message = "Failed to remove members from group chat"
                    });
                }

                return Ok(new Response<RemoveMemberToGroupResponseModel>(AppEnums.ResponseResult.SUCCESS)
                {
                    Data = result,
                    Message = result.Message
                });
            }
            catch (Exception ex)
            {
                return BadRequest(new Response<object>(AppEnums.ResponseResult.ERROR)
                {
                    Message = ex.Message
                });
            }
        }

        [HttpGet("chatroom/members")]
        public async Task<ActionResult> GetListMemberInGroupChat([FromQuery] GetListMemberInGroupChatQuery query, CancellationToken cancellationToken)
        {
            try
            {
                query.UserId = this.UserId;
                var result = await Mediator.Send(query, cancellationToken);
                
                if (result == null)
                {
                    return NotFound(new Response<object>(AppEnums.ResponseResult.ERROR)
                    {
                        Message = "Chat room not found or you do not have access"
                    });
                }

                return Ok(new Response<List<ChatParticipantListModel>>(AppEnums.ResponseResult.SUCCESS)
                {
                    Data = result,
                    Message = "Get list members in group chat successfully"
                });
            }
            catch (Exception ex)
            {
                return BadRequest(new Response<object>(AppEnums.ResponseResult.ERROR)
                {
                    Message = ex.Message
                });
            }
        }

        [HttpGet("chatroom/users-active")]
        public async Task<ActionResult> GetRoomActiveUsers([FromQuery] GetRoomActiveUsersQuery query, CancellationToken cancellationToken)
        {
            try
            {
                var result = await Mediator.Send(query, cancellationToken);
                
                if (result == null)
                {
                    return BadRequest(new Response<object>(AppEnums.ResponseResult.ERROR)
                    {
                        Message = "Failed to get room active users"
                    });
                }

                return Ok(new Response<RoomActiveUsersResponseModel>(AppEnums.ResponseResult.SUCCESS)
                {
                    Data = result,
                    Message = "Get room active users successfully"
                });
            }
            catch (Exception ex)
            {
                return BadRequest(new Response<object>(AppEnums.ResponseResult.ERROR)
                {
                    Message = ex.Message
                });
            }
        }

        [HttpGet("chatroom/attachments")]
        public async Task<ActionResult> GetChatAttachmentsByChatCode([FromQuery] GetChatAttachmentsByChatCodeQuery query, CancellationToken cancellationToken)
        {
            try
            {
                query.UserId = this.UserId;
                
                var result = await Mediator.Send(query, cancellationToken);
                
                if (result == null)
                {
                    return NotFound(new Response<object>(AppEnums.ResponseResult.ERROR)
                    {
                        Message = "Chat room not found or you do not have access"
                    });
                }

                return Ok(new Response<Paged<List<ChatAttachmentModel>>>(AppEnums.ResponseResult.SUCCESS)
                {
                    Data = result,
                    Message = "Get chat room attachments successfully"
                });
            }
            catch (Exception ex)
            {
                return BadRequest(new Response<object>(AppEnums.ResponseResult.ERROR)
                {
                    Message = ex.Message
                });
            }
        }

        [HttpGet("chatroom/friends-exclude-room")]
        public async Task<ActionResult> GetUserFriendsExcludeRoomParticipants([FromQuery] GetUserFriendsExcludeRoomParticipantsQuery query, CancellationToken cancellationToken)
        {
            try
            {
                query.UserId = this.UserId;
                
                var result = await Mediator.Send(query, cancellationToken);

                return Ok(new Response<Paged<List<UserListModel>>>(AppEnums.ResponseResult.SUCCESS)
                {
                    Data = result,
                    Message = "Get user friends excluding room participants successfully"
                });
            }
            catch (Exception ex)
            {
                return BadRequest(new Response<object>(AppEnums.ResponseResult.ERROR)
                {
                    Message = ex.Message
                });
            }
        }

        [HttpPut("chatroom/quiet-status")]
        public async Task<ActionResult> UpdateChatParticipantQuietStatus([FromBody] UpdateChatParticipantQuietStatusCommand command, CancellationToken cancellationToken)
        {
            try
            {
                command.UserId = this.UserId;
                var result = await Mediator.Send(command, cancellationToken);

                if (result == null)
                {
                    return BadRequest(new Response<object>(AppEnums.ResponseResult.ERROR)
                    {
                        Message = "Failed to update quiet status"
                    });
                }

                return Ok(new Response<UpdateChatParticipantQuietStatusResponseModel>(AppEnums.ResponseResult.SUCCESS)
                {
                    Data = result,
                    Message = "Quiet status updated successfully"
                });
            }
            catch (Exception ex)
            {
                return BadRequest(new Response<object>(AppEnums.ResponseResult.ERROR)
                {
                    Message = ex.Message
                });
            }
        }

        [HttpGet("messages")]
        public async Task<ActionResult> GetChatMessagesByChatInfo([FromQuery] GetChatUserMessagesByChatCodeQuery query, CancellationToken cancellationToken)
        {
            query.UserId = this.UserId;
            
            var result = await Mediator.Send(query, cancellationToken);

            if (result == null)
            {
                return NotFound(new Response<object>(AppEnums.ResponseResult.ERROR)
                {
                    Message = "Chat room not found or you do not have access"
                });
            }

            return Ok(new Response<Paged<List<ChatMessageListModel>>>(AppEnums.ResponseResult.SUCCESS)
            {
                Data = result,
                Message = "Get chat messages by chat info successfully"
            });
        }

        [HttpPost("message/mark-read")]
        public async Task<ActionResult> MarkMessageAsRead([FromBody] MarkMessageAsReadCommand command, CancellationToken cancellationToken)
        {
            try
            {
                command.UserId = this.UserId;
                var result = await Mediator.Send(command, cancellationToken);
                if (!result)
                {
                    return BadRequest(new Response<object>(AppEnums.ResponseResult.ERROR)
                    {
                        Message = "Failed to mark message as read"
                    });
                }
                return Ok(new Response<object>(AppEnums.ResponseResult.SUCCESS)
                {
                    Data = null,
                    Message = "Message marked as read successfully"
                });
            }
            catch (Exception ex)
            {
                return BadRequest(new Response<object>(AppEnums.ResponseResult.ERROR)
                {
                    Message = ex.Message
                });
            }
        }

        [HttpPost("message/send")]
        public async Task<ActionResult> SendGroupChatMessage([FromBody] SendMessageToChatRoomCommand command, CancellationToken cancellationToken)
        {
            try
            {
                command.UserId = this.UserId;
                
                var result = await Mediator.Send(command, cancellationToken);

                if (result == null)
                {
                    return BadRequest(new Response<object>(AppEnums.ResponseResult.ERROR)
                    {
                        Message = "Failed to send message"
                    });
                }

                return Ok(new Response<ChatMessageListModel>(AppEnums.ResponseResult.SUCCESS)
                {
                    Data = result,
                    Message = "Message sent successfully"
                });
            }
            catch (Exception ex)
            {
                return BadRequest(new Response<object>(AppEnums.ResponseResult.ERROR)
                {
                    Message = ex.Message
                });
            }
        }

        [HttpPut("message/update")]
        public async Task<ActionResult> UpdateUserChatMessage([FromBody] UpdateMessageInChatRoomCommand command, CancellationToken cancellationToken)
        {
            try
            {
                command.UserId = this.UserId;
                var result = await Mediator.Send(command, cancellationToken);
                if (result == null)
                {
                    return BadRequest(new Response<object>(AppEnums.ResponseResult.ERROR)
                    {
                        Message = "Failed to update message"
                    });
                }
                return Ok(new Response<ChatMessageListModel>(AppEnums.ResponseResult.SUCCESS)
                {
                    Data = result,
                    Message = "Message updated successfully"
                });
            }
            catch (Exception ex)
            {
                return BadRequest(new Response<object>(AppEnums.ResponseResult.ERROR)
                {
                    Message = ex.Message
                });
            }
        }

        [HttpPut("message/revoke")]
        public async Task<ActionResult> RevokeUserChatMessage([FromBody] RevokeMessageInChatRoomCommand command, CancellationToken cancellationToken)
        {
            try
            {
                command.UserId = this.UserId;
                var result = await Mediator.Send(command, cancellationToken);
                if (result == null)
                {
                    return BadRequest(new Response<object>(AppEnums.ResponseResult.ERROR)
                    {
                        Message = "Failed to revoke message"
                    });
                }
                return Ok(new Response<ChatMessageListModel>(AppEnums.ResponseResult.SUCCESS)
                {
                    Data = result,
                    Message = "Message revoked successfully"
                });
            }
            catch (Exception ex)
            {
                return BadRequest(new Response<object>(AppEnums.ResponseResult.ERROR)
                {
                    Message = ex.Message
                });
            }
        }

        [HttpGet("message/reacts")]
        public async Task<ActionResult> GetAllReactionTypes(CancellationToken cancellationToken)
        {
            try
            {
                var query = new GetAllReactionTypesQuery();
                var result = await Mediator.Send(query, cancellationToken);

                return Ok(new Response<List<ReactionTypeListModel>>(AppEnums.ResponseResult.SUCCESS)
                {
                    Data = result,
                    Message = "Get all reaction types successfully"
                });
            }
            catch (Exception ex)
            {
                return BadRequest(new Response<object>(AppEnums.ResponseResult.ERROR)
                {
                    Message = ex.Message
                });
            }
        }

        [HttpPost("message/react")]
        public async Task<ActionResult> ReactMessage([FromBody] ReactMessageInChatRoomCommand command, CancellationToken cancellationToken)
        {
            try
            {
                command.UserId = this.UserId;
                var result = await Mediator.Send(command, cancellationToken);
                if (!result)
                {
                    return BadRequest(new Response<object>(AppEnums.ResponseResult.ERROR)
                    {
                        Message = "Failed to react message"
                    });
                }
                return Ok(new Response<object>(AppEnums.ResponseResult.SUCCESS)
                {
                    Data = null,
                    Message = "React message successfully"
                });
            }
            catch (Exception ex)
            {
                return BadRequest(new Response<object>(AppEnums.ResponseResult.ERROR)
                {
                    Message = ex.Message
                });
            }
        }

        [HttpGet("notifications/counts")]
        public async Task<ActionResult> GetNotificationCounts(CancellationToken cancellationToken)
        {
            try
            {
                var query = new GetNotificationCountsQuery
                {
                    UserId = this.UserId
                };
                
                var result = await Mediator.Send(query, cancellationToken);

                return Ok(new Response<GetNotificationCountsResponseModel>(AppEnums.ResponseResult.SUCCESS)
                {
                    Data = result,
                    Message = "Get notification counts successfully"
                });
            }
            catch (Exception ex)
            {
                return BadRequest(new Response<object>(AppEnums.ResponseResult.ERROR)
                {
                    Message = ex.Message
                });
            }
        }
    }
} 