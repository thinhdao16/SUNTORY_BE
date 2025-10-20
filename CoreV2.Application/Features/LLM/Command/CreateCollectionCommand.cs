using CoreV2.Application.Services;
using CoreV2.Domain.Models.Chat;
using CoreV2.Domain.Models.Common;
using MediatR;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Extensions.Configuration;

namespace CoreV2.Application.Features.LLM.Command
{
    public class CreateCollectionCommand : BaseFields, IRequest<ResponseCreateCollectionModel>
    {
        //public string? CollectionName { get; set; }
        public bool IsPersonal { get; set; }
        public string api_key_value { get; set; }

        public class CreateCollectionCommandHandler : IRequestHandler<CreateCollectionCommand, ResponseCreateCollectionModel>
        {
            private readonly IHttpService _httpService;
            private readonly IConfiguration _configuration;

            public CreateCollectionCommandHandler(
                IHttpService httpService,
                IConfiguration configuration)
            {
                _httpService = httpService;
                _configuration = configuration;
            }

            public async Task<ResponseCreateCollectionModel> Handle(CreateCollectionCommand command, CancellationToken cancellationToken)
            {
                // Create collection
                var baseUrl = _configuration["Llm:BaseUrl"] + "/api/v1/vectorstore/create_collection";
                var queryParams = new Dictionary<string, string>
                {
                    { "collection_name", Guid.NewGuid().ToString() },
                    { "is_personal", command.IsPersonal.ToString().ToLower() }
                };

                var url = QueryHelpers.AddQueryString(baseUrl, queryParams);

                // Ưu tiên lấy KeyDocument từ appsettings, fallback về command.api_key_value
                var keyDocument = _configuration["Llm:ApiKey"];
                var apiKey = !string.IsNullOrEmpty(keyDocument) ? keyDocument : command.api_key_value;

                // Define headers for the HTTP POST request
                var headers = new Dictionary<string, string>
                {
                    { "accept", "application/json" },
                    { "X-API-Key", apiKey },
                };

                // Define the data for the HTTP POST request
                var data = new { };

                try
                {
                    var response = await _httpService.PostAsync<ResponseCreateCollectionModel>(url, data, headers);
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

