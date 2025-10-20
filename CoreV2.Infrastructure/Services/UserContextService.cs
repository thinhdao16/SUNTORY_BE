using CoreV2.Application.Services;
using CoreV2.Domain.Constants;
using Microsoft.AspNetCore.Http;

namespace CoreV2.Infrastructure.Services
{
    public class UserContextService : IUserContextService
    {
        private readonly IHttpContextAccessor _httpContextAccessor;

        public UserContextService(IHttpContextAccessor httpContextAccessor)
        {
            _httpContextAccessor = httpContextAccessor;
        }

        public ulong UserId => Convert.ToUInt64(_httpContextAccessor.HttpContext?.User?.FindFirst(Constants.ClaimUId)?.Value);

        public int UserType => Convert.ToInt32(_httpContextAccessor.HttpContext?.User?.FindFirst(Constants.ClaimUType)?.Value);

        public ulong OrganizationId => Convert.ToUInt64(_httpContextAccessor.HttpContext?.User?.FindFirst(Constants.ClaimOrganization)?.Value);

        public int OrganizationUserRole => Convert.ToInt32(_httpContextAccessor.HttpContext?.User?.FindFirst(Constants.ClaimOrganizationUserRole)?.Value);
    }
}

