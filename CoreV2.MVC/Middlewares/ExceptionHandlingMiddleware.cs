using CoreV2.Application.Helpers;
using CoreV2.Domain.Constants;
using CoreV2.Domain.Models.Common;
using System.ComponentModel.DataAnnotations;
using System.Text.Json;

namespace CoreV2.MVC.Middlewares
{
    public class ExceptionHandlingMiddleware : IMiddleware
    {
        private readonly ILogger<ExceptionHandlingMiddleware> _logger;
        public ExceptionHandlingMiddleware(ILogger<ExceptionHandlingMiddleware> logger) => _logger = logger;

        public async Task InvokeAsync(HttpContext context, RequestDelegate next)
        {
            try
            {
                await next(context);
            }
            catch (Exception e)
            {
                _logger.LogError(e, e.Message);
                await HandleExceptionAsync(context, e);
            }
        }

        private static async Task HandleExceptionAsync(HttpContext httpContext, Exception exception)
        {
            var statusCode = GetStatusCode(exception);
            var response = new Response<object>(AppEnums.ResponseResult.ERROR)
            {
                Message = exception.Message,
                Errors = GetErrors(exception),
            };
            httpContext.Response.ContentType = "application/json";
            httpContext.Response.StatusCode = statusCode;
            await httpContext.Response.WriteAsync(JsonSerializer.Serialize(response, new JsonSerializerOptions
            {
                PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            }));
        }

        private static int GetStatusCode(Exception exception) =>
            exception switch
            {
                BadHttpRequestException => StatusCodes.Status400BadRequest,
                EntryPointNotFoundException => StatusCodes.Status404NotFound,
                ValidationException => StatusCodes.Status400BadRequest,
                _ => StatusCodes.Status500InternalServerError
            };

        private static string GetTitle(Exception exception) =>
            exception switch
            {
                ApplicationException applicationException => applicationException.Message,
                _ => "Server Error"
            };

        private static IDictionary<string, string[]> GetErrors(Exception exception)
        {
            IDictionary<string, string[]> errors = new Dictionary<string, string[]>();
            if (exception != null && UtilsHelper.HasProperty(exception, "Errors"))
            {
                foreach (var e in ((dynamic)exception).Errors)
                {
                    if (errors.ContainsKey(e.PropertyName))
                    {
                        errors[e.PropertyName].Add(e.ErrorMessage);
                    }
                    else
                    {
                        errors[e.PropertyName] = new string[] { e.ErrorMessage };
                    }
                }
            }

            return errors;
        }
    }
}

