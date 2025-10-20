using CoreV2.Application.Services;
using CoreV2.Domain.Models.Chat;
using CoreV2.Domain.Models.Common;
using MediatR;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;

namespace CoreV2.Application.Features.LLM.Command
{
    public class CreateApiKeyLLMCommand : BaseFields, IRequest<ResponseCreateApiKeyLLM>
    {
        public required string KeyExpiresInDay { get; set; }

        public class CreateApiKeyLLMCommandHandler : IRequestHandler<CreateApiKeyLLMCommand, ResponseCreateApiKeyLLM>
        {
            private readonly IHttpService _httpService;
            private readonly IConfiguration _configuration;

            public CreateApiKeyLLMCommandHandler(
                IHttpService httpService,
                IConfiguration configuration)
            {
                _httpService = httpService;
                _configuration = configuration;
            }

            public async Task<ResponseCreateApiKeyLLM> Handle(CreateApiKeyLLMCommand command, CancellationToken cancellationToken)
            {

                // Define the URL and headers for the HTTP POST request
                var url = _configuration["Llm:BaseUrl"] + "/api/v1/api-keys/create";
                var headers = new Dictionary<string, string>
                {
                    { "accept", "application/json" }
                };

                // Define the data for the HTTP POST request
                var data = new
                {
                    user_id = command.UserId.ToString(),
                    organization_id = command.OrganizationId.ToString(),
                    name = Guid.NewGuid().ToString(),
                    expires_in_days = command.KeyExpiresInDay.ToString()
                };

                try
                {
                    // Make the HTTP POST request
                    var response = await _httpService.PostAsync<ResponseCreateApiKeyLLM>(url, data, headers);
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
                            throw new BadHttpRequestException(errorMessage);

                        case 400:
                            errorMessage = "Bad Request: Invalid parameters.";
                            throw new BadHttpRequestException(errorMessage);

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

