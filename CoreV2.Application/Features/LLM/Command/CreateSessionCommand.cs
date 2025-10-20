using CoreV2.Application.Services;
using CoreV2.Domain.Models.Chat;
using CoreV2.Domain.Models.Common;
using MediatR;
using Microsoft.Extensions.Configuration;

namespace CoreV2.Application.Features.LLM.Command
{
    public class CreateSessionCommand : BaseFields, IRequest<ResponseCreateSessionModel>
    {
        public string api_key_value { get; set; }

        public class CreateSessionCommandHandler : IRequestHandler<CreateSessionCommand, ResponseCreateSessionModel>
        {
            private readonly IHttpService _httpService;
            private readonly IConfiguration _configuration;

            public CreateSessionCommandHandler(
                IHttpService httpService,
                IConfiguration configuration)
            {
                _httpService = httpService;
                _configuration = configuration;
            }

            public async Task<ResponseCreateSessionModel> Handle(CreateSessionCommand command, CancellationToken cancellationToken)
            {
                var userId = command.UserId;
                var url = $"{_configuration["Llm:BaseUrl"]}/api/v1/{userId}/create_session";

                // Ưu tiên lấy KeyDocument từ appsettings, fallback về command.api_key_value
                var keyDocument = _configuration["Llm:ApiKey"];
                var apiKey = !string.IsNullOrEmpty(keyDocument) ? keyDocument : command.api_key_value;

                // Define the URL and headers for the HTTP POST request
                var headers = new Dictionary<string, string>
                {
                    { "accept", "application/json" },
                    { "X-API-Key", apiKey },
                };

                // Define the data for the HTTP POST request
                var data = new
                {
                };

                try
                {
                    var response = await _httpService.PostAsync<ResponseCreateSessionModel>(url, data, headers);
                    return response;
                }
                catch (HttpRequestException ex)
                {
                    var statusCode = ex.StatusCode.HasValue ? (int)ex.StatusCode.Value : 500;
                    string errorMessage;

                    switch (statusCode)
                    {
                        case 401:
                            errorMessage = "Unauthorized: Invalid or missing API key.";
                            throw new UnauthorizedAccessException(errorMessage);

                        case 400:
                            errorMessage = "Bad Request: Invalid parameters.";
                            throw new ArgumentException(errorMessage);

                        case 404:
                            errorMessage = "Not Found: The requested resource does not exist.";
                            throw new KeyNotFoundException(errorMessage);

                        case 500:
                            errorMessage = "Internal Server Error: Something went wrong on the server.";
                            throw new InvalidOperationException(errorMessage);

                        default:
                            errorMessage = $"Request failed with status code {statusCode}: {ex.Message}";
                            throw new HttpRequestException(errorMessage, ex, ex.StatusCode);
                    }
                }
                catch (Exception ex)
                {
                    throw;
                }
            }
        }
    }
}

