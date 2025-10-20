using CoreV2.Application.Services;
using CoreV2.Domain.Models.LLM;
using CoreV2.Domain.Models.Common;
using Microsoft.Extensions.Options;
using MediatR;
using Microsoft.AspNetCore.Http;
using Newtonsoft.Json;

namespace CoreV2.Application.Features.LLM.Command
{
    public class GenerateDescriptionCommand : IRequest<ResponseGenerateDescriptionModel>
    {
        public required string name { get; set; }
        public required decimal price { get; set; }
        public required string currency { get; set; }
        public string? description { get; set; } = string.Empty;
        public string? category { get; set; } = string.Empty;
        public string? cultural_style { get; set; } = string.Empty;
        public string? country { get; set; } = string.Empty;


        public class GenerateDescriptionCommandHandler : IRequestHandler<GenerateDescriptionCommand, ResponseGenerateDescriptionModel>
        {
            private readonly IHttpService _httpService;
            private readonly IOptions<LLMConfig> _llmConfig;

            public GenerateDescriptionCommandHandler(IHttpService httpService, IOptions<LLMConfig> llmConfig)
            {
                _httpService = httpService;
                _llmConfig = llmConfig;
            }

            public async Task<ResponseGenerateDescriptionModel> Handle(GenerateDescriptionCommand request, CancellationToken cancellationToken)
            {
                var config = _llmConfig.Value;
                if (config == null) throw new Exception("LLM config is not set");

                var url = $"{config.BaseUrl}/api/v1/menu/generate-description?provider_type={config.ProviderType}&model_name={config.DefaultModel}";
                var headers = new Dictionary<string, string>
                {
                    { "accept", "application/json" },
                    { "api-key-review", $"{config.ApiKey}" },
                };

                var data = new RequestGenerateDescriptionModel
                {
                    name = request.name,
                    price = request.price,
                    currency = request.currency,
                    description = request.description,
                    category = request.category,
                    cultural_style = request.cultural_style,
                    country = request.country
                };

                try
                {
                    var response = await _httpService.PostAsync<ResponseGenerateDescriptionModel>(url, data, headers);
                    if (response == null) throw new Exception("Failed to generate description");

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
                    throw new Exception("Failed to generate description", ex);
                }
            }
        }
    }
}