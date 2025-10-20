using CoreV2.Application.Services;
using CoreV2.Domain.Constants;
using CoreV2.Domain.Models.Common;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;

namespace CoreV2.Infrastructure.Services
{
    public class TokenService : ITokenService
    {
        private readonly JWT _jwt;

        public TokenService(IOptions<JWT> jwt)
        {
            _jwt = jwt.Value;
        }

        public JwtSecurityToken GenerateAccessToken(string email, ulong userId, string name, ulong organizationId,
            int organizationUserRole, int userType)
        {
            var claims = new[]
            {
                new Claim(JwtRegisteredClaimNames.Sub, name),
                new Claim(JwtRegisteredClaimNames.Email, email),
                new Claim(Constants.ClaimUId, userId.ToString()),
                new Claim(Constants.ClaimOrganization, organizationId.ToString()),
                new Claim(Constants.ClaimOrganizationUserRole, organizationUserRole.ToString()),
                new Claim(Constants.ClaimUType, userType.ToString()),
            };

            var symmetricSecurityKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_jwt.Key));
            var signingCredentials = new SigningCredentials(symmetricSecurityKey, SecurityAlgorithms.HmacSha256);
            var jwtSecurityToken = new JwtSecurityToken(
                issuer: _jwt.Issuer,
                audience: _jwt.Audience,
                claims: claims,
                expires: DateTime.UtcNow.AddMinutes(_jwt.DurationInMinutes),
                signingCredentials: signingCredentials);

            return jwtSecurityToken;
        }

        public JwtSecurityToken? ValidateJwtToken(string token)
        {
            var tokenHandler = new JwtSecurityTokenHandler();
            var key = Encoding.ASCII.GetBytes(_jwt.Key);

            try
            {
                tokenHandler.ValidateToken(token, new TokenValidationParameters
                {
                    ValidateIssuerSigningKey = true,
                    ValidateIssuer = true,
                    ValidateAudience = true,
                    ValidateLifetime = true,
                    ClockSkew = TimeSpan.Zero,
                    ValidIssuer = _jwt.Issuer,
                    ValidAudience = _jwt.Audience,
                    IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_jwt.Key))
                }, out SecurityToken validatedToken);

                var jwtToken = (JwtSecurityToken)validatedToken;

                return jwtToken;
            }
            catch
            {
                return null;
            }
        }

        //public RefreshToken CreateRefreshToken(ApplicationUser user, string IPAddress)
        //{
        //    var refreshToken = new RefreshToken
        //    {
        //        Value = Guid.NewGuid().ToString("N"),
        //        Expiration = DateTime.UtcNow.AddDays(7),
        //        Used = false,
        //        IPAddress = IPAddress,
        //        UserId = user.Id,
        //        Status = NormalStatus.Active,
        //        CreateDate = DateTime.Now,
        //        CreateUserId = user.Id,
        //    };

        //    return refreshToken;
        //}
    }
}

