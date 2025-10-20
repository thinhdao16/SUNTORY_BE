using System.IdentityModel.Tokens.Jwt;

namespace CoreV2.Application.Services
{
    public interface ITokenService
    {
        JwtSecurityToken GenerateAccessToken(string email, ulong userId, string name, ulong organizationId, int organizationUserRole, int userType);
        JwtSecurityToken? ValidateJwtToken(string token);
    }
}

