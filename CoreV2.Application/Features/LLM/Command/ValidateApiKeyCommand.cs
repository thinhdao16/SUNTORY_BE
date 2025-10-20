using CoreV2.Application.Services;
using CoreV2.Domain.Models.Chat;
using CoreV2.Domain.Models.Common;
using MediatR;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;

namespace CoreV2.Application.Features.LLM.Command
{
    public class ValidateApiKeyCommand : BaseFields, IRequest<ResponseValidateApiKeyLLM>
    {
        public string ApiKeyValue { get; set; }

        public class ValidateApiKeyCommandHandler : IRequestHandler<ValidateApiKeyCommand, ResponseValidateApiKeyLLM>
        {
            private readonly IHttpService _httpService;
            private readonly IConfiguration _configuration;

            public ValidateApiKeyCommandHandler(
                IHttpService httpService,
                IConfiguration configuration)
            {
                _httpService = httpService;
                _configuration = configuration;
            }

            public async Task<ResponseValidateApiKeyLLM> Handle(ValidateApiKeyCommand command, CancellationToken cancellationToken)
            {
                if (string.IsNullOrEmpty(command.ApiKeyValue))
                {
                    throw new BadHttpRequestException("Unauthorized: Invalid or missing API key.");
                }

                // Define the URL and headers for the HTTP POST request
                var url = _configuration["Llm:BaseUrl"] + "/api/v1/api-keys/validate";
                var headers = new Dictionary<string, string>
                {
                    { "accept", "application/json" }
                };

                // Define the data for the HTTP POST request
                var data = new
                {
                    api_key = command.ApiKeyValue.ToString()
                };

                try
                {
                    // Make the HTTP POST request
                    var response = await _httpService.PostAsync<ResponseValidateApiKeyLLM>(url, data, headers);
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

