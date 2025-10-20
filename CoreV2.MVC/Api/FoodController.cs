using Asp.Versioning;
using CoreV2.Application.Features.Food.Queries;
using CoreV2.Domain.Models.Common;
using CoreV2.Domain.Models.Food;
using CoreV2.Domain.Constants;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;

namespace CoreV2.MVC.Api
{
    [Authorize]
    [ControllerName("food")]
    public class FoodController : BaseV1Controller
    {
        [HttpGet("list-food")]
        public async Task<IActionResult> ListFood([FromQuery] ListFoodQuery query)
        {
            var result = await Mediator.Send(query);
            return Ok(new Response<Paged<List<FoodModel>>>(AppEnums.ResponseResult.SUCCESS)
            {
                Data = result
            });
        }
    }
}