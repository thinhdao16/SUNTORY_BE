using Asp.Versioning;
using MediatR;
using CoreV2.Application.Features.S3.Commands;
using Microsoft.AspNetCore.Mvc;
using CoreV2.Domain.Constants;
using CoreV2.Domain.Models.Common;
using CoreV2.Domain.Entities;
using CoreV2.Application.Features.S3.Queries;
using CoreV2.Domain.Models.S3;
using Microsoft.AspNetCore.Authorization;

namespace CoreV2.MVC.Api
{
    [Authorize]
    [ControllerName("s3-bucket")]
    public class S3BucketController : BaseV1Controller
    {
        private readonly IMediator _mediator;

        public S3BucketController(IMediator mediator)
        {
            _mediator = mediator;
        }

        [HttpPost("upload")]
        public async Task<ActionResult> UploadFile([FromForm] CreateS3FileInfoCommand command, CancellationToken cancellationToken)
        {
            command.UserId = this.UserId;

            return Ok(new Response<S3FileInfoModel>(AppEnums.ResponseResult.SUCCESS)
            {
                Data = await _mediator.Send(command, cancellationToken),
            });
        }

        [HttpGet("presigned-url")]
        public async Task<ActionResult> GetPreSignedUrl([FromQuery] GetPreSignedUrlQuery query, CancellationToken cancellationToken)
        {
            return Ok(new Response<List<string>>(AppEnums.ResponseResult.SUCCESS)
            {
                Data = await _mediator.Send(query, cancellationToken),
            });
        }

        [HttpGet("friendly-url")]
        public async Task<ActionResult> GetFriendlyUrl([FromQuery] GetFriendlyUrlQuery query, CancellationToken cancellationToken)
        {
            return Ok(new Response<List<string>>(AppEnums.ResponseResult.SUCCESS)
            {
                Data = await _mediator.Send(query, cancellationToken),
            });
        }

        [HttpGet("file-info")]
        public async Task<ActionResult> GetFileInfo([FromQuery] S3FileInfoQuery query, CancellationToken cancellationToken)
        {
            query.UserId = this.UserId;

            return Ok(new Response<S3FileInfoModel>(AppEnums.ResponseResult.SUCCESS)
            {
                Data = await _mediator.Send(query, cancellationToken),
            });
        }

        [HttpGet("s3-keys")]
        public async Task<ActionResult> GetS3Keys([FromQuery] GetS3KeysQuery query, CancellationToken cancellationToken)
        {
            return Ok(new Response<List<S3KeyModel>>(AppEnums.ResponseResult.SUCCESS)
            {
                Data = await _mediator.Send(query, cancellationToken),
            });
        }

        [HttpGet("public-url")]
        public async Task<ActionResult> GetPublicUrlFromKey([FromQuery] GetPublicUrlFromKeyQuery query, CancellationToken cancellationToken)
        {
            return Ok(new Response<string>(AppEnums.ResponseResult.SUCCESS)
            {
                Data = await _mediator.Send(query, cancellationToken),
            });
        }
    }
}