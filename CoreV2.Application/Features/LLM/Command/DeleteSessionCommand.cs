using CoreV2.Application.Features.ApiKey.Queries;
using CoreV2.Application.Services;
using CoreV2.Domain.Models.Chat;
using CoreV2.Domain.Models.Common;
using MediatR;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using System.Text.Json;

namespace CoreV2.Application.Features.LLM.Command
{
    public class DeleteSessionCommand : BaseFields, IRequest<ResponseDeleteSessionChat>
    {
        public string? SessionId { get; set; }
        public bool? IsDeleteDocument { get; set; }
        public bool? IsDeleteCollection { get; set; }

        public class DeleteSessionCommandHandler : IRequestHandler<DeleteSessionCommand, ResponseDeleteSessionChat>
        {
            private readonly IHttpService _httpService;
            private readonly IConfiguration _configuration;
            private readonly IMediator _mediator;

            public DeleteSessionCommandHandler(
                IHttpService httpService,
                IConfiguration configuration,
                IMediator mediator)
            {
                _httpService = httpService;
                _configuration = configuration;
                _mediator = mediator;
            }

            public async Task<ResponseDeleteSessionChat> Handle(DeleteSessionCommand command, CancellationToken cancellationToken)
            {
                // Ưu tiên lấy KeyDocument từ appsettings, fallback về API key từ database
                var keyDocument = _configuration["Llm:ApiKey"];
                string apiKeyValue;

                if (!string.IsNullOrEmpty(keyDocument))
                {
                    apiKeyValue = keyDocument;
                }
                else
                {
                    var apiKey = await _mediator.Send(new GetDetailByUserOrganizationlApiKeyQuery(), cancellationToken);
                    apiKeyValue = apiKey.ApiKeyValue;
                }

                // Construct the base URL
                var baseUrl = $"{_configuration["Llm:BaseUrl"]}/api/v1/{command.SessionId}";

                // Define query parameters with default false if null
                var queryParams = new Dictionary<string, string>
                {
                    { "delete_documents", (command.IsDeleteDocument ?? false).ToString().ToLower() },
                    { "delete_collections", (command.IsDeleteCollection ?? false).ToString().ToLower() }
                };
                var url = QueryHelpers.AddQueryString(baseUrl, queryParams);

                // Define headers for the HTTP DELETE request
                var headers = new Dictionary<string, string>
                {
                    { "accept", "application/json" },
                    { "X-API-Key", apiKeyValue }
                };

                try
                {
                    using var response = await _httpService.DeleteAsync(url, headers);
                    response.EnsureSuccessStatusCode();

                    var responseContent = await response.Content.ReadAsStringAsync();

                    if (string.IsNullOrEmpty(responseContent))
                    {
                        return new ResponseDeleteSessionChat { Status = "Failed", Message = "No content", Data = null };
                    }

                    var result = JsonSerializer.Deserialize<ResponseDeleteSessionChat>(responseContent);
                    return result;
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
                            if (!string.IsNullOrEmpty(ex.Message))
                            {
                                return new ResponseDeleteSessionChat { Status = "Failed", Message = ex.Message, Data = null };
                            }
                            errorMessage = "Internal Server Error: Something went wrong on the server.";
                            throw new InvalidOperationException(errorMessage);

                        default:
                            errorMessage = $"Request failed with status code {statusCode}: {ex.Message}";
                            throw new HttpRequestException(errorMessage, ex, ex.StatusCode);
                    }
                }
                catch (Exception ex)
                {
                    return new ResponseDeleteSessionChat { Status = "Failed", Message = "Error system", Data = null };
                }
            }
        }
    }
}