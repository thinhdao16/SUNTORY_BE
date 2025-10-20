using CoreV2.Application.Services;
using CoreV2.Domain.Models.Chat;
using CoreV2.Domain.Constants;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using System.Text;
using System.Text.Json;

namespace CoreV2.Infrastructure.Services
{
    public class DocumentTranslationService : IDocumentTranslationService
    {
        private readonly HttpClient _httpClient;
        private readonly ILogger<DocumentTranslationService> _logger;
        private readonly IConfiguration _configuration;
        private readonly JsonSerializerOptions _jsonOptions;

        public DocumentTranslationService(HttpClient httpClient, ILogger<DocumentTranslationService> logger, IConfiguration configuration)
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
            
            _logger.LogInformation("DocumentTranslationService configured with HttpClient timeout: {TimeoutSeconds} seconds", _httpClient.Timeout.TotalSeconds);
            
            _jsonOptions = new JsonSerializerOptions
            {
                PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower,
                WriteIndented = true
            };
        }

        public async Task<string> GetDocumentTranslationAsync(DocumentTranslationRequestModel request, CancellationToken cancellationToken = default)
        {
            try
            {
                var apiUrl = $"{_configuration["LLM:BaseUrl"]}/api/v1/contract-analysis/chat-agent"; // {_configuration["LLM:BaseUrl"]}/api/v1/contract-analysis
                
                var jsonContent = JsonSerializer.Serialize(request, _jsonOptions);
                var content = new StringContent(jsonContent, Encoding.UTF8, "application/json");
                
                // Add X-API-Key header
                _httpClient.DefaultRequestHeaders.Remove("X-API-Key");
                _httpClient.DefaultRequestHeaders.Add("X-API-Key", _configuration["LLM:ApiKey"]);

                _logger.LogInformation("Calling DocumentTranslation API: {ApiUrl} with timeout: {Timeout}", apiUrl, _httpClient.Timeout);
                _logger.LogInformation("Request: {Request}", jsonContent);
                
                var response = await _httpClient.PostAsync(apiUrl, content, cancellationToken);

                _logger.LogInformation("Response: {Response}", JsonSerializer.Serialize(response, new JsonSerializerOptions
                {
                    WriteIndented = true
                }));
                
                if (response.IsSuccessStatusCode)
                {
                    var responseContent = await response.Content.ReadAsStringAsync(cancellationToken);

                    _logger.LogInformation("Response Content: {ResponseContent}", responseContent);
                    
                    var apiResponse = JsonSerializer.Deserialize<DocumentTranslationResponseModel>(responseContent, _jsonOptions);
                    
                    if (apiResponse?.Data?.Analysis != null)
                    {
                        _logger.LogInformation("DocumentTranslation API call successful");
                        return apiResponse.Data.Analysis;
                    }
                    else
                    {
                        _logger.LogWarning("DocumentTranslation API returned empty analysis");
                        return "Unable to translate the document at this time. Please try again later.";
                    }
                }
                else
                {
                    _logger.LogError("DocumentTranslation API call failed with status: {StatusCode}", response.StatusCode);
                    return "Document translation service is temporarily unavailable. Please try again later.";
                }
            }
            catch (HttpRequestException ex)
            {
                _logger.LogError(ex, "Network error when calling DocumentTranslation API");
                return "Unable to connect to the document translation service. Please check your network connection.";
            }
            catch (TaskCanceledException ex)
            {
                _logger.LogError(ex, "DocumentTranslation API call timeout after {Timeout}", _httpClient.Timeout);
                return "Document translation request has timed out. Please try again.";
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Unexpected error when calling DocumentTranslation API");
                return "An unexpected error occurred. Please try again later.";
            }
        }

        public async IAsyncEnumerable<string> GetDocumentTranslationStreamAsync(DocumentTranslationRequestModel request, [System.Runtime.CompilerServices.EnumeratorCancellation] CancellationToken cancellationToken = default)
        {
            var apiUrl = $"{_configuration["LLM:BaseUrl"]}/api/v1/contract-analysis/agent-stream"; // $"{_configuration["LLM:BaseUrl"]}/api/v1/contract-analysis/stream"
            var jsonContent = JsonSerializer.Serialize(request, _jsonOptions);
            var content = new StringContent(jsonContent, Encoding.UTF8, "application/json");

            // Add X-API-Key header
            _httpClient.DefaultRequestHeaders.Remove("X-API-Key");
            _httpClient.DefaultRequestHeaders.Add("X-API-Key", _configuration["LLM:ApiKey"]);

            _logger.LogInformation("Calling DocumentTranslation stream API: {ApiUrl} with timeout: {Timeout}", apiUrl, _httpClient.Timeout);
            _logger.LogInformation("Request: {Request}", jsonContent);

            IAsyncEnumerable<string>? stream = null;
            string? errorMessage = null;

            try
            {
                stream = ProcessStreamAsync(apiUrl, content, cancellationToken);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error calling DocumentTranslation stream API");
                errorMessage = "An unexpected error occurred. Please try again later.";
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
                _logger.LogError("DocumentTranslation stream API request is timeout after {TimeoutSeconds} seconds!", timeoutSeconds);
                throw new DocumentTranslationTimeoutException(timeoutSeconds, "DocumentTranslation request timed out");
            }

            using var response = await requestTask;

            _logger.LogInformation("Response DocumentTranslation: {Response}", JsonSerializer.Serialize(response, new JsonSerializerOptions
            {
                WriteIndented = true
            }));
            
            if (!response.IsSuccessStatusCode)
            {
                _logger.LogError("DocumentTranslation stream API call failed with status: {StatusCode}", response.StatusCode);
                yield return "Document translation service is temporarily unavailable. Please try again later.";
                yield break;
            }

            _logger.LogInformation("DocumentTranslation stream API call successful, starting to read stream");
            
            using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
            using var reader = new StreamReader(stream);

            string? line;
            bool isInStageResponse = false;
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
                    // Kiểm tra và bỏ qua các chunk từ [STAGE] đến [RESPONSE]
                    if (contentText.Trim() == "[STAGE]")
                    {
                        isInStageResponse = true;
                        _logger.LogInformation("Skipping [STAGE] chunk");
                        yield return "";
                        continue;
                    }
                    
                    if (contentText.Trim() == "[RESPONSE]")
                    {
                        isInStageResponse = false;
                        _logger.LogInformation("Skipping [RESPONSE] chunk");
                        yield return "";
                        continue;
                    }
                    
                    if (isInStageResponse)
                    {
                        _logger.LogInformation("Skipping chunk in stage-response range: {Content}", contentText);
                        yield return "";
                        continue;
                    }

                    _logger.LogInformation("Yielding chunk: {Content}", contentText);
                    yield return contentText;
                }
            }
        }
    }
} 