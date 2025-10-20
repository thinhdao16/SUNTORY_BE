using System;
using CoreV2.Application.Extensions;
using CoreV2.Domain.Constants;
using CoreV2.Domain.Models.Common;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace CoreV2.MVC.Filters
{
	public class ValidationFilter : IAsyncActionFilter
    {
        public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
        {
            if (!context.ModelState.IsValid)
            {
                var errors = context.ModelState.Where(x => x.Value.Errors.Count > 0)
                .ToDictionary(
                        kvp => kvp.Key.ToCamelCase(),
                        kvp => kvp.Value.Errors.Select(e => e.ErrorMessage).ToArray()
                    );

                var response = new Response<object>(AppEnums.ResponseResult.ERROR)
                {
                    Result = AppEnums.ResponseResult.ERROR,
                    Message = "Please check input fields",
                    Errors = errors,
                };

                context.Result = new BadRequestObjectResult(response);
                return;
            }

            await next();
        }

        public void OnActionExecuted(ActionExecutedContext context)
        {

        }
    }
}

