using CoreV2.Application.Services;
using CoreV2.Application.Features.ChatBot.Commands;
using CoreV2.Domain.Constants;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using System.Text;
using System.Text.Json;

namespace CoreV2.Infrastructure.Services
{
    public class ChatAgentService : IChatAgentService
    {
        private readonly HttpClient _httpClient;
        private readonly ILogger<ChatAgentService> _logger;
        private readonly IConfiguration _configuration;
        private readonly JsonSerializerOptions _jsonOptions;

        public ChatAgentService(HttpClient httpClient, ILogger<ChatAgentService> logger, IConfiguration configuration)
        {
            _httpClient = httpClient;
            _logger = logger;
            _configuration = configuration;
            
            // Timeout đã được cấu hình trong DI container, nhưng đảm bảo nó được set đúng
            var timeoutSeconds = _configuration.GetValue<int>("LLM:TimeoutSeconds", 600);
            
            // Chỉ set timeout nếu nó chưa được cấu hình hoặc khác với cấu hình mong muốn
            if (_httpClient.Timeout != TimeSpan.FromSeconds(timeoutSeconds))
            {
                _httpClient.Timeout = TimeSpan.FromSeconds(timeoutSeconds);
                _logger.LogInformation("HttpClient timeout adjusted to: {TimeoutSeconds} seconds", timeoutSeconds);
            }
            
            _logger.LogInformation("ChatAgentService configured with HttpClient timeout: {TimeoutSeconds} seconds", _httpClient.Timeout.TotalSeconds);
            
            _jsonOptions = new JsonSerializerOptions
            {
                PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower,
                WriteIndented = false
            };
        }

        public async Task<string> GetChatAgentResponseAsync(ChatAgentRequestModel request, CancellationToken cancellationToken = default)
        {
            try
            {
                var apiUrl = $"{_configuration["LLM:BaseUrl"]}/api/v1/chat/provider/chat-agent";
                
                var jsonContent = JsonSerializer.Serialize(request, _jsonOptions);
                var content = new StringContent(jsonContent, Encoding.UTF8, "application/json");

                // Add X-API-Key header
                _httpClient.DefaultRequestHeaders.Remove("X-API-Key");
                _httpClient.DefaultRequestHeaders.Add("X-API-Key", _configuration["LLM:ApiKey"]);

                _logger.LogInformation("Calling Chat Agent API: {ApiUrl} with timeout: {Timeout}", apiUrl, _httpClient.Timeout);
                _logger.LogInformation("Request: {Request}", jsonContent);
                
                var response = await _httpClient.PostAsync(apiUrl, content, cancellationToken);

                _logger.LogInformation("Response: {Response}", response);
                
                if (response.IsSuccessStatusCode)
                {
                    var responseContent = await response.Content.ReadAsStringAsync(cancellationToken);
                    _logger.LogInformation("API Response: {ResponseContent}", responseContent);

                    var chatAgentResponse = JsonSerializer.Deserialize<ChatAgentResponseModel>(responseContent, new JsonSerializerOptions
                    {
                        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
                    });

                    return chatAgentResponse?.Content ?? "No response received from chat agent.";
                }
                else
                {
                    var errorContent = await response.Content.ReadAsStringAsync(cancellationToken);
                    _logger.LogError("Chat Agent API error. Status: {StatusCode}, Content: {ErrorContent}", 
                        response.StatusCode, errorContent);
                    return "Sorry, the chat service is temporarily unavailable. Please try again later.";
                }
            }
            catch (HttpRequestException ex)
            {
                _logger.LogError(ex, "HTTP error when calling Chat Agent API");
                return "Sorry, there was a network error. Please check your connection and try again.";
            }
            catch (TaskCanceledException ex)
            {
                _logger.LogError(ex, "Chat Agent API request timed out after {Timeout}", _httpClient.Timeout);
                return "Sorry, the request timed out. Please try again.";
            }
            catch (JsonException ex)
            {
                _logger.LogError(ex, "Error deserializing Chat Agent API response");
                return "Sorry, there was an error processing the response. Please try again.";
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Unexpected error when calling Chat Agent API");
                return "An unexpected error occurred. Please try again later.";
            }
        }

        public async IAsyncEnumerable<string> GetChatAgentStreamAsync(ChatAgentRequestModel request, [System.Runtime.CompilerServices.EnumeratorCancellation] CancellationToken cancellationToken = default)
        {
            var apiUrl = $"{_configuration["LLM:BaseUrl"]}/api/v1/chat/provider/chat-agent/agent-stream"; // $"{_configuration["LLM:BaseUrl"]}/api/v1/chat/provider/chat-agent/stream"
            var jsonContent = JsonSerializer.Serialize(request, _jsonOptions);
            var content = new StringContent(jsonContent, Encoding.UTF8, "application/json");

            // Add X-API-Key header
            _httpClient.DefaultRequestHeaders.Remove("X-API-Key");
            _httpClient.DefaultRequestHeaders.Add("X-API-Key", _configuration["LLM:ApiKey"]);

            _logger.LogInformation("Calling Chat Agent Stream API: {ApiUrl} with timeout: {Timeout}", apiUrl, _httpClient.Timeout);
            _logger.LogInformation("Request: {Request}", jsonContent);

            IAsyncEnumerable<string>? stream = null;
            string? errorMessage = null;

            try
            {
                stream = ProcessStreamAsync(apiUrl, content, cancellationToken);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error calling Chat Agent stream API");
                errorMessage = "Chat service is temporarily unavailable. Please try again later.";
            }

            if (stream != null)
            {
                await foreach (var chunk in stream)
                {
                    yield return chunk;
                }
            }
            else if (errorMessage != null)
            {
                yield return errorMessage;
            }
        }

        private async IAsyncEnumerable<string> ProcessStreamAsync(string apiUrl, StringContent content, [System.Runtime.CompilerServices.EnumeratorCancellation] CancellationToken cancellationToken = default)
        {
            // Timeout handling với Task.WhenAny
            var requestTask = _httpClient.PostAsync(apiUrl, content, cancellationToken);
            var timeoutSeconds = _configuration.GetValue<int>("LLM:TimeoutSeconds", 300); // Default 300 seconds cho stream
            var timeoutTask = Task.Delay(TimeSpan.FromSeconds(timeoutSeconds), cancellationToken);

            var completedTask = await Task.WhenAny(requestTask, timeoutTask);

            if (completedTask == timeoutTask)
            {
                _logger.LogError("Chat Agent stream API request is timeout after {TimeoutSeconds} seconds!", timeoutSeconds);
                throw new ChatAgentTimeoutException(timeoutSeconds, "Chat Agent request timed out");
            }

            using var response = await requestTask;

            _logger.LogInformation("Response ChatAgent: {Response}", JsonSerializer.Serialize(response, new JsonSerializerOptions
            {
                WriteIndented = true
            }));
            
            if (!response.IsSuccessStatusCode)
            {
                _logger.LogError("Chat Agent stream API call failed with status: {StatusCode}", response.StatusCode);
                yield return "Chat service is temporarily unavailable. Please try again later.";
                yield break;
            }

            _logger.LogInformation("Chat Agent stream API call successful, starting to read stream");
            
            using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
            using var reader = new StreamReader(stream);

            string? line;
            while ((line = await reader.ReadLineAsync()) != null)
            {
                if (cancellationToken.IsCancellationRequested)
                {
                    _logger.LogInformation("Stream reading cancelled by user");
                    yield break;
                }

                if (string.IsNullOrWhiteSpace(line))
                    continue;

                if (line.Trim() == "[DONE]")
                {
                    _logger.LogInformation("Stream completed with [DONE] marker");
                    yield break;
                }

                string? contentText = null;
                try
                {
                    var chunkData = JsonSerializer.Deserialize<JsonElement>(line);
                    if (chunkData.TryGetProperty("content", out var contentElement))
                    {
                        contentText = contentElement.GetString();
                    }
                }
                catch (JsonException ex)
                {
                    _logger.LogWarning(ex, "Failed to parse JSON chunk: {Line}", line);
                    continue;
                }

                if (!string.IsNullOrEmpty(contentText))
                {
                    _logger.LogDebug("Yielding chunk: {Content}", contentText);
                    yield return contentText;
                }
            }
        }
    }
} 