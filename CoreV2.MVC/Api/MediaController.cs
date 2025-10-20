using Asp.Versioning;
using CoreV2.Application.Features.Media.Commands;
using CoreV2.Domain.Constants;
using CoreV2.Domain.Models.Common;
using CoreV2.Domain.Models.Media;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

// For more information on enabling Web API for empty projects, visit https://go.microsoft.com/fwlink/?LinkID=397860

namespace CoreV2.MVC.Api
{
    [Authorize]
    [ControllerName("media")]
    public class MediaController : BaseV1Controller
    {
        [HttpPost("upload")]
        public async Task<IActionResult> CreateMediaStore([FromForm] CreateMediaCommand command)
        {
            var medium = await Mediator.Send(command);

            return Ok(new Response<List<MediaListModel>>(AppEnums.ResponseResult.SUCCESS)
            {
                Data = medium,
            });
        }

        [HttpPost("upload-prefix")]
        public async Task<IActionResult> CreatePrefixMediaStore([FromForm] CreatePrefixMediaCommand command)
        {
            var medium = await Mediator.Send(command);

            return Ok(new Response<List<MediaListModel>>(AppEnums.ResponseResult.SUCCESS)
            {
                Data = medium,
            });
        }

        [HttpPost("upload-news")]
        public async Task<IActionResult> CreateMediaByNews([FromForm] CreateMediaByNewsCommand command)
        {
            var medium = await Mediator.Send(command);

            return Ok(new Response<List<MediaListModel>>(AppEnums.ResponseResult.SUCCESS)
            {
                Data = medium,
            });
        }

        [HttpPost("delete")]
        public async Task<IActionResult> DeletePrefixMediaStore([FromForm] DeleteMediaCommand command)
        {
            var mediaRemoves = await Mediator.Send(command);

            return Ok(new Response<List<MediaRemoveListModel>>(AppEnums.ResponseResult.SUCCESS)
            {
                Data = mediaRemoves,
            });
        }
    }
}

