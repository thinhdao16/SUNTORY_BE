using CoreV2.Application.Services;
using CoreV2.Domain.Models.Chat;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using System.Text.Json;

namespace CoreV2.Infrastructure.Services
{
    public class SessionService : ISessionService
    {
        private readonly HttpClient _httpClient;
        private readonly IConfiguration _configuration;
        private readonly ILogger<SessionService> _logger;

        public SessionService(
            HttpClient httpClient,
            IConfiguration configuration,
            ILogger<SessionService> logger)
        {
            _httpClient = httpClient;
            _configuration = configuration;
            _logger = logger;
            
            // Timeout đã được cấu hình trong DI container, nhưng đảm bảo nó được set đúng
            var timeoutSeconds = _configuration.GetValue<int>("LLM:TimeoutSeconds", 600);
            
            // Chỉ set timeout nếu nó chưa được cấu hình hoặc khác với cấu hình mong muốn
            if (_httpClient.Timeout != TimeSpan.FromSeconds(timeoutSeconds))
            {
                _httpClient.Timeout = TimeSpan.FromSeconds(timeoutSeconds);
                _logger.LogInformation("HttpClient timeout adjusted to: {TimeoutSeconds} seconds", timeoutSeconds);
            }
            
            _logger.LogInformation("SessionService configured with HttpClient timeout: {TimeoutSeconds} seconds", _httpClient.Timeout.TotalSeconds);
        }

        public async Task<string> CreateNewSessionAsync(string chatCode, CancellationToken cancellationToken = default)
        {
            try
            {
                var apiUrl = $"{_configuration["LLM:BaseUrl"]}/api/v1/sessions/create-session?user_id={chatCode}";
                
                // Add X-API-Key header
                _httpClient.DefaultRequestHeaders.Remove("X-API-Key");
                _httpClient.DefaultRequestHeaders.Add("X-API-Key", _configuration["LLM:ApiKey"]);

                _logger.LogInformation("Creating new session for chat code: {ChatCode}", chatCode);
                _logger.LogInformation("API URL: {ApiUrl}", apiUrl);

                var response = await _httpClient.PostAsync(apiUrl, null, cancellationToken);
                _logger.LogInformation("Response: {Response}", response);

                if (response.IsSuccessStatusCode)
                {
                    var responseContent = await response.Content.ReadAsStringAsync(cancellationToken);
                    _logger.LogInformation("Create session API Response: {ResponseContent}", responseContent);

                    var sessionResponse = JsonSerializer.Deserialize<CreateSessionResponseModel>(responseContent, new JsonSerializerOptions
                    {
                        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
                    });

                    if (sessionResponse?.Status == "Success" && !string.IsNullOrEmpty(sessionResponse.Data))
                    {
                        _logger.LogInformation("Successfully created session {SessionId} for chat {ChatCode}", sessionResponse.Data, chatCode);
                        return sessionResponse.Data;
                    }
                }
                else
                {
                    var errorContent = await response.Content.ReadAsStringAsync(cancellationToken);
                    _logger.LogError("Create session API error. Status: {StatusCode}, Content: {ErrorContent}", 
                        response.StatusCode, errorContent);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error creating new session for chat code {ChatCode}", chatCode);
            }

            return string.Empty;
        }
    }
} 