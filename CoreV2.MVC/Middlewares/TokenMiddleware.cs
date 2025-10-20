using System;
namespace CoreV2.MVC.Middlewares
{
	public class TokenMiddleware
	{
        private readonly RequestDelegate _next;

        public TokenMiddleware(RequestDelegate next)
        {
            _next = next;
        }

        public async Task InvokeAsync(HttpContext context)
        {
            // Lấy token từ header
            if (context.Request.Headers.TryGetValue("Authorization", out var token))
            {
                string tokenValue = token.ToString().Replace("Bearer ", "").Trim();

                // Xử lý token tại đây (ví dụ lưu vào context)
                context.Items["Token"] = tokenValue;
            }

            // Gọi middleware tiếp theo
            await _next(context);
        }
    }
}

