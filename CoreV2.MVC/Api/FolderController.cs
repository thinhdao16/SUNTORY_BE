using Asp.Versioning;
using CoreV2.Application.Features.Folder.Commands;
using CoreV2.Application.Features.Folder.Queries;
using CoreV2.Domain.Constants;
using CoreV2.Domain.Models.Common;
using CoreV2.Domain.Models.Folder;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

// For more information on enabling Web API for empty projects, visit https://go.microsoft.com/fwlink/?LinkID=397860

namespace CoreV2.MVC.Api
{
    [Authorize]
    [ControllerName("folder")]
    public class FolderController : BaseV1Controller
    {
        [HttpGet("list")]
        public async Task<ActionResult> GetList([FromQuery] GetListFolderQuery query, CancellationToken cancellationToken)
        {
            query.UserId = this.UserId;
            query.OrganizationId = this.OrganizationId;
            query.OrganizationUserRole = this.OrganizationUserRole;

            var folders = await Mediator.Send(query, cancellationToken);

            return Ok(new Response<List<FolderListModel>>(AppEnums.ResponseResult.SUCCESS)
            {
                Data = folders,
            });
        }

        [HttpGet("paged")]
        public async Task<ActionResult> GetPagination([FromQuery] GetPaginationFolderQuery query, CancellationToken cancellationToken)
        {
            query.UserId = this.UserId;
            query.OrganizationId = this.OrganizationId;
            query.OrganizationUserRole = this.OrganizationUserRole;

            var paged = await Mediator.Send(query, cancellationToken);

            return Ok(new Response<Paged<List<FolderListModel>>>(AppEnums.ResponseResult.SUCCESS)
            {
                Data = paged,
            });
        }

        [HttpGet("detail/{id}")]
        public async Task<ActionResult> GetDetail(ulong id, CancellationToken cancellationToken)
        {
            var query = new GetDetailFolderQuery
            {
                Id = id,
                UserId = this.UserId,
                OrganizationId = this.OrganizationId,
                OrganizationUserRole = this.OrganizationUserRole,
            };

            var folder = await Mediator.Send(query, cancellationToken);

            return Ok(new Response<FolderModel>(AppEnums.ResponseResult.SUCCESS)
            {
                Data = folder,
            });
        }

        [HttpGet("generate-code")]
        public async Task<ActionResult> GenerateCode(CancellationToken cancellationToken)
        {
            var query = new GenerateCodeFolderQuery
            {
                UserId = this.UserId,
            };

            var code = await Mediator.Send(query, cancellationToken);

            return Ok(new Response<string>(AppEnums.ResponseResult.SUCCESS)
            {
                Data = code,
            });
        }

        [HttpPost("create")]
        public async Task<ActionResult> Create([FromBody] CreateFolderCommand command, CancellationToken cancellationToken)
        {
            command.UserId = this.UserId;
            command.OrganizationId = this.OrganizationId;
            command.OrganizationUserRole = this.OrganizationUserRole;

            var folder = await Mediator.Send(command, cancellationToken);

            return Ok(new Response<FolderModel>(AppEnums.ResponseResult.SUCCESS)
            {
                Data = folder,
            });
        }

        [HttpPut("update")]
        public async Task<ActionResult> Update([FromBody] UpdateFolderCommand command, CancellationToken cancellationToken)
        {
            command.UserId = this.UserId;
            command.OrganizationId = this.OrganizationId;
            command.OrganizationUserRole = this.OrganizationUserRole;

            var folder = await Mediator.Send(command, cancellationToken);

            return Ok(new Response<FolderModel>(AppEnums.ResponseResult.SUCCESS)
            {
                Data = folder,
            });
        }

        [HttpDelete("remove/{id}")]
        public async Task<ActionResult> Remove(ulong id, CancellationToken cancellationToken)
        {
            var command = new DeleteFolderCommand
            {
                Id = id,
                UserId = this.UserId,
                OrganizationId = this.OrganizationId,
                OrganizationUserRole = this.OrganizationUserRole,
            };

            await Mediator.Send(command, cancellationToken);

            return Ok(new Response<ulong>(AppEnums.ResponseResult.SUCCESS)
            {
                Data = id,
            });
        }
    }
}

