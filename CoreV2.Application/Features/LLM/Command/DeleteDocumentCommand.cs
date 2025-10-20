using CoreV2.Application.Features.ApiKey.Queries;
using CoreV2.Application.Services;
using CoreV2.Domain.Models.Common;
using CoreV2.Domain.Models.Document;
using MediatR;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Extensions.Configuration;
using System.Text.Json;

namespace CoreV2.Application.Features.LLM.Command
{
    public class DeleteDocumentCommand : BaseFields, IRequest<ResponseDeleteFilechat>
    {
        public string? Url { get; set; }
        public string? Name { get; set; }
        public string? CollectionName { get; set; }

        public class DeleteFileChatCommandHandler : IRequestHandler<DeleteDocumentCommand, ResponseDeleteFilechat>
        {
            private readonly IHttpService _httpService;
            private readonly IConfiguration _configuration;
            private readonly IMediator _mediator;

            public DeleteFileChatCommandHandler(
                IHttpService httpService,
                IConfiguration configuration,
                IMediator mediator)
            {
                _httpService = httpService;
                _configuration = configuration;
                _mediator = mediator;
            }

            public async Task<ResponseDeleteFilechat> Handle(DeleteDocumentCommand command, CancellationToken cancellationToken)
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

                // Create collection
                var baseUrl = _configuration["Llm:BaseUrl"] + "/api/v1/document/upload";
                var queryParams = new Dictionary<string, string>
                {
                    { "collection_name", command.CollectionName },
                    { "backend", "docling" }
                };

                var url = QueryHelpers.AddQueryString(baseUrl, queryParams);

                // Define the URL and headers for the HTTP POST request
                var headers = new Dictionary<string, string>
                {
                    { "accept", "application/json" },
                    { "X-API-Key", apiKeyValue },
                };

                // Define the data for the HTTP POST request
                var data = new
                {
                    urls = new[]
                    {
                        new
                        {
                            url = command.Url,
                            filename = command.Name
                        }
                    }
                };

                try
                {
                    var response = await _httpService.DeleteAsync(url, headers);
                    var responseContent = await response.Content.ReadAsStringAsync();
                    var result = JsonSerializer.Deserialize<ResponseDeleteFilechat>(responseContent);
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

