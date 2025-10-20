using CoreV2.Application.Services;
using Microsoft.AspNetCore.Http; // Thêm namespace này
using Microsoft.Extensions.Logging;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;

namespace CoreV2.Infrastructure.Services
{
    public class HttpService : IHttpService
    {
        private readonly HttpClient _httpClient;
        private readonly ILogger<HttpService> _logger; // Thêm ILogger

        public HttpService(HttpClient httpClient, ILogger<HttpService> logger)
        {
            _httpClient = httpClient;
            _logger = logger; // Inject ILogger
            _httpClient.Timeout = TimeSpan.FromSeconds(3600);
        }

        private static HttpRequestMessage CreateRequest(HttpMethod method, string url, object? data, Dictionary<string, string>? headers)
        {
            var request = new HttpRequestMessage(method, url);

            if (headers != null)
            {
                foreach (var header in headers)
                {
                    request.Headers.TryAddWithoutValidation(header.Key, header.Value);
                }
            }

            if (data != null)
            {
                var json = JsonSerializer.Serialize(data);
                request.Content = new StringContent(json, Encoding.UTF8, "application/json");
            }

            return request;
        }

        private async Task<T> SendRequestAsync<T>(HttpRequestMessage request)
        {
            _logger.LogInformation("Sending {Method} request to {Url}", request.Method, request.RequestUri);
            if (request.Content != null)
            {
                var requestBody = await request.Content.ReadAsStringAsync();
                _logger.LogInformation("Request body: {RequestBody}", requestBody);
                _logger.LogDebug("Request body: {RequestBody}", requestBody);
            }

            using var response = await _httpClient.SendAsync(request);

            _logger.LogInformation("Received response with status code {StatusCode} from {Url}", (int)response.StatusCode, request.RequestUri);

            if (!response.IsSuccessStatusCode)
            {
                var errorContent = await response.Content.ReadAsStringAsync();
                var errorMessage = $"Request failed: {(int)response.StatusCode}, Response: {errorContent}";

                if (response.StatusCode == System.Net.HttpStatusCode.Unauthorized)
                {
                    _logger.LogWarning("Unauthorized request to {Url}. Response: {ErrorContent}", request.RequestUri, errorContent);
                }
                else
                {
                    _logger.LogError("Request failed with status code {StatusCode}. Response: {ErrorContent}", (int)response.StatusCode, errorContent);
                }

                throw new HttpRequestException(errorMessage, null, response.StatusCode);
            }

            try
            {
                var result = await response.Content.ReadFromJsonAsync<T>();
                if (result == null)
                {
                    _logger.LogError("Failed to parse response from {Url}", request.RequestUri);
                    throw new Exception("Response parsing error");
                }
                return result;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error parsing response from {Url}", request.RequestUri);
                throw;
            }
        }

        public async Task<T> GetAsync<T>(string url, Dictionary<string, string>? headers = null)
        {
            using var request = CreateRequest(HttpMethod.Get, url, null, headers);
            return await SendRequestAsync<T>(request);
        }

        public async Task<T> PostAsync<T>(string url, object data, Dictionary<string, string>? headers = null)
        {
            using var request = CreateRequest(HttpMethod.Post, url, data, headers);
            return await SendRequestAsync<T>(request);
        }

        public async Task<T> PutAsync<T>(string url, object data, Dictionary<string, string>? headers = null)
        {
            using var request = CreateRequest(HttpMethod.Put, url, data, headers);
            return await SendRequestAsync<T>(request);
        }

        public async Task<HttpResponseMessage> DeleteAsync(string url, Dictionary<string, string>? headers = null)
        {
            using var request = CreateRequest(HttpMethod.Delete, url, null, headers);
            _logger.LogInformation("Sending DELETE request to {Url}", url);

            try
            {
                using var response = await _httpClient.SendAsync(request);
                _logger.LogInformation("Received response with status code {StatusCode} from {Url}", (int)response.StatusCode, url);

                if (!response.IsSuccessStatusCode)
                {
                    var errorContent = await response.Content.ReadAsStringAsync();
                    var errorMessage = $"Request failed: {(int)response.StatusCode}, Response: {errorContent}";

                    _logger.LogError("DELETE request failed with status code {StatusCode}. Response: {ErrorContent}", (int)response.StatusCode, errorContent);

                    throw new HttpRequestException(errorMessage, null, response.StatusCode);
                }

                return response;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "An error occurred while sending DELETE request to {Url}", url);
                throw;
            }
        }
    }
}