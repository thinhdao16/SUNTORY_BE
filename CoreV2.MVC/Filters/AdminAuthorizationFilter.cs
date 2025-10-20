using System;
using CoreV2.Application.Helpers;
using CoreV2.Domain.Constants;
using Microsoft.AspNetCore.Mvc.Filters;

namespace CoreV2.MVC.Filters
{
	public class AdminAuthorizationFilter : IAsyncAuthorizationFilter
    {
        public async Task OnAuthorizationAsync(AuthorizationFilterContext context)
        {
            if (context.HttpContext.User.Identity == null || !context.HttpContext.User.Identity.IsAuthenticated)
            {
                context.Result = new Microsoft.AspNetCore.Mvc.UnauthorizedResult();
                return;
            }

            var userType = Convert.ToInt32(context.HttpContext.User.FindFirst(Constants.ClaimUType).Value);

            if(!userType.IsAdmin())
            {
                context.Result = new Microsoft.AspNetCore.Mvc.UnauthorizedResult();
                return;
            }
        }
    }
}

