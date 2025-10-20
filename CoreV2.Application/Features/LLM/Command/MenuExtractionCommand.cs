using CoreV2.Application.Services;
using CoreV2.Domain.Models.LLM;
using MediatR;
using Microsoft.Extensions.Options;
using CoreV2.Domain.Models.Common;
using Microsoft.AspNetCore.Http;

namespace CoreV2.Application.Features.LLM.Command
{
    public class MenuExtractionCommand : IRequest<ResponseMenuExtraction>
    {
        public required string ImageUrl { get; set; }

        public class MenuExtractionCommandHandler : IRequestHandler<MenuExtractionCommand, ResponseMenuExtraction>
        {
            private readonly IHttpService _httpService;
            private readonly IOptions<LLMConfig> _llmConfig;

            public MenuExtractionCommandHandler(
                IHttpService httpService,
                IOptions<LLMConfig> llmConfig)
            {
                _httpService = httpService;
                _llmConfig = llmConfig;
            }

            public async Task<ResponseMenuExtraction> Handle(MenuExtractionCommand request, CancellationToken cancellationToken)
            {
                var config = _llmConfig.Value;
                if (config == null) throw new Exception("LLM config is not set");

                var url = $"{config.BaseUrl}/api/v1/menu/menu-extraction";
                var headers = new Dictionary<string, string>
                {
                    { "accept", "application/json" },
                    { "api-key-review", $"{config.ApiKey}" }
                };

                var data = new RequestMenuTranslationModel
                {
                    image_path = request.ImageUrl,
                    provider_type = config.ProviderType,
                    model_name = config.DefaultModel
                };

                try
                {
                    var response = await _httpService.PostAsync<ResponseMenuExtraction>(url, data, headers);
                    if (response == null) throw new Exception("Failed to get menu extraction");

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
                    throw new Exception("Failed to get menu extraction", ex);
                }
            }
        }
    }
}