using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using System.Text;

namespace CoreV2.MVC.Attributes
{
    public class BasicAuthAttribute : Attribute, IAuthorizationFilter
    {
        private const string AuthHeaderName = "Authorization";
        private const string Username = "your-username";
        private const string Password = "your-password";

        public BasicAuthAttribute()
        {

        }

        public void OnAuthorization(AuthorizationFilterContext context)
        {
            var authHeader = context.HttpContext.Request.Headers[AuthHeaderName];

            if (string.IsNullOrEmpty(authHeader))
            {
                context.Result = new UnauthorizedResult();
                return;
            }

            if (authHeader.ToString().StartsWith("Basic ", StringComparison.OrdinalIgnoreCase))
            {
                var encodedCredentials = authHeader.ToString().Substring("Basic ".Length).Trim();
                var decodedCredentials = Encoding.UTF8.GetString(Convert.FromBase64String(encodedCredentials));

                var credentials = decodedCredentials.Split(':', 2);
                if (credentials.Length == 2 && credentials[0] == Username && credentials[1] == Password)
                {
                    // Xác thực thành công
                    return;
                }
            }

            // Xác thực thất bại
            context.Result = new UnauthorizedResult();
        }
    }
}

