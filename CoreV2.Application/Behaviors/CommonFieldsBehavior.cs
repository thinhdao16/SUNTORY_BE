using CoreV2.Application.Services;
using CoreV2.Domain.Models.Common;
using MediatR;

namespace CoreV2.Application.Behaviors
{
    public class CommonFieldsBehavior<TRequest, TResponse> : IPipelineBehavior<TRequest, TResponse> where TRequest : BaseFields
    {
        private readonly IUserContextService _userContextService;

        public CommonFieldsBehavior(IUserContextService userContextService)
        {
            _userContextService = userContextService;
        }

        public async Task<TResponse> Handle(TRequest request, RequestHandlerDelegate<TResponse> next, CancellationToken cancellationToken)
        {
            request.UserId = _userContextService.UserId;
            request.UserType = _userContextService.UserType;
            request.OrganizationId = _userContextService.OrganizationId;
            request.OrganizationUserRole = _userContextService.OrganizationUserRole;

            return await next();
        }
    }
}

