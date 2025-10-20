using CoreV2.Application.Features.ApiKey.Queries;
using MediatR;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using System.Net.Http.Headers;
using System.Text;

namespace CoreV2.Application.Features.LLM.Command
{
    public class StreamChatSseCommand : IRequest
    {
        public string SessionId { get; set; }
        public string QuestionInput { get; set; }
        public string ModelName { get; set; }
        public string CollectionName { get; set; }
    }

    public class StreamChatSseCommandHandler : IRequestHandler<StreamChatSseCommand>
    {
        private readonly HttpClient _httpClient;
        private readonly IMediator _mediator;
        private readonly IConfiguration _configuration;
        private readonly IHttpContextAccessor _httpContextAccessor;

        public StreamChatSseCommandHandler(
            IHttpClientFactory httpClientFactory,
            IMediator mediator,
            IConfiguration configuration,
            IHttpContextAccessor httpContextAccessor)
        {
            _httpClient = httpClientFactory.CreateClient();
            _httpClient.BaseAddress = new Uri(configuration["Llm:BaseUrl"] + "/");
            _httpClient.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("text/event-stream"));
            _httpClient.Timeout = TimeSpan.FromMinutes(10);

            _mediator = mediator;
            _configuration = configuration;
            _httpContextAccessor = httpContextAccessor;
        }

        public async Task Handle(StreamChatSseCommand command, CancellationToken cancellationToken)
        {
            var response = _httpContextAccessor.HttpContext.Response;

            // Thiết lập headers cho SSE
            response.Headers.Append("Content-Type", "text/event-stream");
            response.Headers.Append("Cache-Control", "no-cache");
            response.Headers.Append("Connection", "keep-alive");

            if (string.IsNullOrEmpty(command.QuestionInput))
            {
                response.StatusCode = 400;
                await response.WriteAsync("data: Bad Request - Missing question input\n\n");
                return;
            }

            try
            {
                // Ưu tiên lấy KeyDocument từ appsettings, fallback về API key từ database
                var keyDocument = _configuration["Llm:ApiKey"];
                string apiKey;

                if (!string.IsNullOrEmpty(keyDocument))
                {
                    apiKey = keyDocument;
                }
                else
                {
                    var apiKeyModel = await _mediator.Send(new GetDetailByUserOrganizationlApiKeyQuery(), cancellationToken);
                    apiKey = apiKeyModel.ApiKeyValue;
                }

                var apiRequest = new HttpRequestMessage(HttpMethod.Post, "api/v1/chat/stream/sse")
                {
                    Content = new StringContent(
                        System.Text.Json.JsonSerializer.Serialize(new
                        {
                            session_id = command.SessionId,
                            question_input = command.QuestionInput,
                            model_name = command.ModelName,
                            collection_name = command.CollectionName,
                            use_multi_collection = true
                        }),
                        Encoding.UTF8,
                        "application/json")
                };
                apiRequest.Headers.Add("X-API-Key", apiKey);

                using var apiResponse = await _httpClient.SendAsync(apiRequest, HttpCompletionOption.ResponseHeadersRead, cancellationToken);
                apiResponse.EnsureSuccessStatusCode();

                await using var stream = await apiResponse.Content.ReadAsStreamAsync();
                if (!stream.CanRead)
                {
                    await response.WriteAsync("data: Upstream API stream closed unexpectedly\n\n");
                    return;
                }

                using var reader = new StreamReader(stream);
                while (!reader.EndOfStream && !cancellationToken.IsCancellationRequested)
                {
                    var line = await reader.ReadLineAsync();
                    if (line == null)
                    {
                        break;
                    }
                    if (!string.IsNullOrEmpty(line))
                    {
                        await response.WriteAsync($"{line}\n");
                        await response.Body.FlushAsync();
                    }
                }
            }
            catch (HttpRequestException ex)
            {
                await response.WriteAsync($"data: Error calling upstream API: {ex.Message}\n\n");
            }
            catch (Exception ex)
            {
                await response.WriteAsync($"data: Internal server error: {ex.Message}\n\n");
            }
            finally
            {
                await response.Body.FlushAsync();
            }
        }
    }
}
