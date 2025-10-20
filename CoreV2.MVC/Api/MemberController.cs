using Asp.Versioning;
using AutoMapper;
using CoreV2.Application.Features.Member.Commands;
using CoreV2.Application.Features.Member.Queries;
using CoreV2.Domain.Constants;
using CoreV2.Domain.Models.Common;
using CoreV2.Domain.Models.Member;
using CoreV2.MVC.DTOs.Member;
using CoreV2.MVC.Filters;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CoreV2.MVC.Api
{
    [Authorize]
    [ControllerName("member")]
    public class MemberController : BaseV1Controller
    {
        private readonly IMapper _mapper;

        public MemberController(IMapper mapper)
        {
            _mapper = mapper;
        }

        [HttpGet("list")]
        [TypeFilter(typeof(AdminAuthorizationFilter))]
        public async Task<ActionResult> GetList([FromQuery] GetListMemberQuery query, CancellationToken cancellationToken)
        {
            var members = await Mediator.Send(query, cancellationToken);

            return Ok(new Response<List<MemberListModel>>(AppEnums.ResponseResult.SUCCESS)
            {
                Data = members,
            });
        }

        [HttpGet("paged")]
        public async Task<ActionResult> GetPagination([FromQuery] GetPaginationMemberQuery query, CancellationToken cancellationToken)
        {
            var paged = await Mediator.Send(query, cancellationToken);

            return Ok(new Response<Paged<List<MemberListModel>>>(AppEnums.ResponseResult.SUCCESS)
            {
                Data = paged,
            });
        }

        [HttpGet("detail/{id}")]
        [TypeFilter(typeof(AdminAuthorizationFilter))]
        public async Task<ActionResult> GetDetail(ulong id, CancellationToken cancellationToken)
        {
            var query = new GetDetailMemberQuery
            {
                Id = id,
            };

            var member = await Mediator.Send(query, cancellationToken);

            return Ok(new Response<MemberModel>(AppEnums.ResponseResult.SUCCESS)
            {
                Data = member,
            });
        }

        [HttpPost("create")]
        [TypeFilter(typeof(AdminAuthorizationFilter))]
        public async Task<ActionResult> Create([FromBody] CreateMemberCommand command, CancellationToken cancellationToken)
        {
            var member = await Mediator.Send(command, cancellationToken);

            return Ok(new Response<MemberModel>(AppEnums.ResponseResult.SUCCESS)
            {
                Data = member,
            });
        }

        [HttpPut("update/{id}")]
        [TypeFilter(typeof(AdminAuthorizationFilter))]
        public async Task<ActionResult> Update([FromBody] UpdateMemberCommand command, CancellationToken cancellationToken)
        {
            var member = await Mediator.Send(command, cancellationToken);

            return Ok(new Response<MemberModel>(AppEnums.ResponseResult.SUCCESS)
            {
                Data = member,
            });
        }

        [HttpDelete("remove/{id}")]
        [TypeFilter(typeof(AdminAuthorizationFilter))]
        public async Task<ActionResult> Remove(ulong id, CancellationToken cancellationToken)
        {
            var command = new DeleteMemberCommand
            {
                Id = id,
            };

            await Mediator.Send(command, cancellationToken);

            return Ok(new Response<ulong>(AppEnums.ResponseResult.SUCCESS)
            {
                Data = id,
            });
        }

        [HttpPatch("remove-multiple")]
        [TypeFilter(typeof(AdminAuthorizationFilter))]
        public async Task<ActionResult> Remove([FromBody] DeleteMultipleMemberCommand command, CancellationToken cancellationToken)
        {
            var result = await Mediator.Send(command, cancellationToken);

            return Ok(new Response<List<ulong>>(AppEnums.ResponseResult.SUCCESS)
            {
                Data = result,
            });
        }

        [HttpGet("pagination-selection")]
        public async Task<ActionResult> GetPaginationSelection([FromQuery] MemberPaginationSelectionDTO dto, CancellationToken cancellationToken)
        {
            var query = _mapper.Map<GetPaginationSelectionMemberQuery>(dto);
            var news = await Mediator.Send(query, cancellationToken);

            return Ok(new Response<List<MemberSelectionModel>>(AppEnums.ResponseResult.SUCCESS)
            {
                Data = news,
            });
        }
    }
}
