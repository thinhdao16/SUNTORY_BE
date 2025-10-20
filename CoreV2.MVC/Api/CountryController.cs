using Asp.Versioning;
using CoreV2.Application.Features.Country.Queries;
using CoreV2.Domain.Constants;
using CoreV2.Domain.Models.Common;
using CoreV2.Domain.Models.Country;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

// For more information on enabling Web API for empty projects, visit https://go.microsoft.com/fwlink/?LinkID=397860

namespace CoreV2.MVC.Api
{
    [Authorize]
    [ControllerName("country")]
    public class CountryController : BaseV1Controller
    {
        [AllowAnonymous]
        [HttpGet("list")]
        public async Task<ActionResult> GetList([FromQuery] GetListCountryQuery query, CancellationToken cancellationToken)
        {
            var countries = await Mediator.Send(query, cancellationToken);

            return Ok(new Response<List<CountryListModel>>(AppEnums.ResponseResult.SUCCESS)
            {
                Data = countries,
            });
        }
    }
}

