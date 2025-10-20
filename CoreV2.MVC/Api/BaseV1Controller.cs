using Asp.Versioning;
using CoreV2.Domain.Constants;
using CoreV2.MVC.Filters;
using MediatR;
using Microsoft.AspNetCore.Mvc;

// For more information on enabling Web API for empty projects, visit https://go.microsoft.com/fwlink/?LinkID=397860

namespace CoreV2.MVC.Api
{
    [ApiController]
    [ApiVersion(1)]
    [TypeFilter(typeof(ValidationFilter))]
    [Route("api/v{version:apiVersion}/[controller]")]
    public class BaseV1Controller : Controller
    {
        private IMediator _mediator;
        protected IMediator Mediator => _mediator ??= HttpContext.RequestServices.GetService<IMediator>();

        protected ulong UserId => Convert.ToUInt64(HttpContext.User.FindFirst(Constants.ClaimUId).Value);
        protected int UserType => Convert.ToInt32(HttpContext.User.FindFirst(Constants.ClaimUType).Value);

        protected ulong OrganizationId => Convert.ToUInt64(HttpContext.User.FindFirst(Constants.ClaimOrganization).Value);
        protected int OrganizationUserRole => Convert.ToInt32(HttpContext.User.FindFirst(Constants.ClaimOrganizationUserRole).Value);

        protected string DetectIpAddress()
        {
            if (Request.Headers.ContainsKey("X-Forwarded-For"))
                return Request.Headers["X-Forwarded-For"];
            else
                return HttpContext.Connection.RemoteIpAddress.MapToIPv4().ToString();
        }
    }
}

