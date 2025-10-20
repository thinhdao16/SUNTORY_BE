using CoreV2.Application.Services;
using CoreV2.Domain.Models.Translation;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using System.Text;
using System.Text.Json;

namespace CoreV2.Infrastructure.Services
{
    public class EmotionAwareTranslationService : IEmotionAwareTranslationService
    {
        private readonly HttpClient _httpClient;
        private readonly ILogger<EmotionAwareTranslationService> _logger;
        private readonly IConfiguration _configuration;
        private readonly JsonSerializerOptions _jsonOptions;

        public EmotionAwareTranslationService(HttpClient httpClient, ILogger<EmotionAwareTranslationService> logger, IConfiguration configuration)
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
            
            _logger.LogInformation("EmotionAwareTranslationService configured with HttpClient timeout: {TimeoutSeconds} seconds", _httpClient.Timeout.TotalSeconds);
            
            _jsonOptions = new JsonSerializerOptions
            {
                PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower,
                WriteIndented = true
            };
        }

        public async Task<EmotionAwareTranslationResponseModel?> GetEmotionAwareTranslationAsync(EmotionAwareTranslationRequestModel request, CancellationToken cancellationToken = default)
        {
            try
            {
                var apiUrl = $"{_configuration["LLM:BaseUrl"]}/api/v1/translate/emotion-aware";
                
                var jsonContent = JsonSerializer.Serialize(request, _jsonOptions);
                var content = new StringContent(jsonContent, Encoding.UTF8, "application/json");

                // Add X-API-Key header
                _httpClient.DefaultRequestHeaders.Remove("X-API-Key");
                _httpClient.DefaultRequestHeaders.Add("X-API-Key", _configuration["LLM:ApiKey"]);

                _logger.LogInformation("Calling EmotionAware Translation API: {ApiUrl} with timeout: {Timeout}", apiUrl, _httpClient.Timeout);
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
                    
                    var apiResponse = JsonSerializer.Deserialize<EmotionAwareTranslationResponseModel>(responseContent, _jsonOptions);
                    
                    if (apiResponse?.Data != null)
                    {
                        _logger.LogInformation("EmotionAware Translation API call successful");
                        return apiResponse;
                    }
                    else
                    {
                        _logger.LogWarning("EmotionAware Translation API returned empty data");
                        return null;
                    }
                }
                else
                {
                    _logger.LogError("EmotionAware Translation API call failed with status: {StatusCode}", response.StatusCode);
                    return null;
                }
            }
            catch (HttpRequestException ex)
            {
                _logger.LogError(ex, "Network error when calling EmotionAware Translation API");
                return null;
            }
            catch (TaskCanceledException ex)
            {
                _logger.LogError(ex, "EmotionAware Translation API call timeout after {Timeout}", _httpClient.Timeout);
                return null;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Unexpected error when calling EmotionAware Translation API");
                return null;
            }
        }

        public async Task<TranslationChatResponseModel?> GetTranslationChatAsync(TranslationChatRequestModel request, CancellationToken cancellationToken = default)
        {
            try
            {
                var apiUrl = $"{_configuration["LLM:BaseUrl"]}/api/v1/translate/provider";
                
                var jsonContent = JsonSerializer.Serialize(request, _jsonOptions);
                var content = new StringContent(jsonContent, Encoding.UTF8, "application/json");

                // Add X-API-Key header
                _httpClient.DefaultRequestHeaders.Remove("X-API-Key");
                _httpClient.DefaultRequestHeaders.Add("X-API-Key", _configuration["LLM:ApiKey"]);

                _logger.LogInformation("Calling Translation Chat API: {ApiUrl} with timeout: {Timeout}", apiUrl, _httpClient.Timeout);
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
                    
                    var apiResponse = JsonSerializer.Deserialize<TranslationChatResponseModel>(responseContent, _jsonOptions);
                    
                    if (apiResponse?.Data != null)
                    {
                        _logger.LogInformation("Translation Chat API call successful");
                        return apiResponse;
                    }
                    else
                    {
                        _logger.LogWarning("Translation Chat API returned empty data");
                        return null;
                    }
                }
                else
                {
                    _logger.LogError("Translation Chat API call failed with status: {StatusCode}", response.StatusCode);
                    return null;
                }
            }
            catch (HttpRequestException ex)
            {
                _logger.LogError(ex, "Network error when calling Translation Chat API");
                return null;
            }
            catch (TaskCanceledException ex)
            {
                _logger.LogError(ex, "Translation Chat API call timeout after {Timeout}", _httpClient.Timeout);
                return null;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Unexpected error when calling Translation Chat API");
                return null;
            }
        }
    }
} 