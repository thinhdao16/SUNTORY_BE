using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using System.Web;

namespace CoreV2.Infrastructure.Services.External
{
    public class ComfyUIApi
    {
        private readonly string _baseUrl;
        private readonly string _wsUrl;
        private readonly HttpClient _httpClient;
        private readonly ILogger<ComfyUIApi> _logger;

        public ComfyUIApi(string baseUrl = "http://127.0.0.1:8188", ILogger<ComfyUIApi> logger = null)
        {
            _baseUrl = baseUrl.TrimEnd('/');
            _wsUrl = _baseUrl.Replace("http", "ws");
            _httpClient = new HttpClient();
            _logger = logger;
        }

        public async Task<(JsonElement? Response, Exception Error)> QueuePromptAsync(string requestId, JsonElement prompt)
        {
            string url = $"{_baseUrl}/prompt";
            try
            {
                var requestData = new
                {
                    prompt = prompt,
                    client_id = requestId
                };

                var content = new StringContent(
                    JsonSerializer.Serialize(requestData),
                    Encoding.UTF8,
                    "application/json");

                _logger?.LogInformation($"URL ComfyUIApi: {url}");
                //_logger?.LogInformation($"Request data: {JsonSerializer.Serialize(requestData)}");

                var response = await _httpClient.PostAsync(url, content);

                _logger?.LogInformation($"Response status code: {response.StatusCode}");

                if (response.IsSuccessStatusCode)
                {
                    string responseContent = await response.Content.ReadAsStringAsync();
                    _logger?.LogInformation($"Response content: {responseContent}");
                    return (JsonDocument.Parse(responseContent).RootElement, null);
                }
                return (null, new Exception($"Unexpected status code: {response.StatusCode}"));
            }
            catch (Exception ex)
            {
                return (null, ex);
            }
        }

        public async Task<(byte[] ImageData, Exception Error)> GetImageAsync(string filename, string subfolder, string folderType)
        {
            var queryParams = new Dictionary<string, string>
            {
                { "filename", filename },
                { "subfolder", subfolder },
                { "type", folderType }
            };

            var queryString = string.Join("&", queryParams.Select(kvp => $"{kvp.Key}={HttpUtility.UrlEncode(kvp.Value)}"));
            string url = $"{_baseUrl}/view?{queryString}";

            _logger?.LogInformation($"URL GetImageAsync: {url}");

            try
            {
                var response = await _httpClient.GetAsync(url);
                if (response.IsSuccessStatusCode)
                {
                    byte[] data = await response.Content.ReadAsByteArrayAsync();
                    return (data, null);
                }
                return (null, new Exception($"Unexpected status code: {response.StatusCode}"));
            }
            catch (Exception ex)
            {
                return (null, ex);
            }
        }
        
        public async Task<string> GetImageUrlAsync(string filename)
        {
            string url = $"{_baseUrl}/view?filename={filename}";
            _logger?.LogInformation($"URL GetImageUrlAsync: {url}");
            try
            {
                var request = new HttpRequestMessage(HttpMethod.Head, url);
                var response = await _httpClient.SendAsync(request);
                if (response.IsSuccessStatusCode)
                {
                    return url;
                }
                return null;
            }
            catch (Exception ex)
            {
                _logger?.LogError($"Error GetImageUrlAsync: {ex}");
                throw;
            }
        }

        public async Task<(JsonElement? History, Exception Error)> GetHistoryAsync(string promptId)
        {
            string url = $"{_baseUrl}/history/{promptId}";
            _logger?.LogInformation($"URL GetHistoryAsync: {url}");
            try
            {
                var response = await _httpClient.GetAsync(url);
                if (response.IsSuccessStatusCode)
                {
                    string responseContent = await response.Content.ReadAsStringAsync();
                    return (JsonDocument.Parse(responseContent).RootElement, null);
                }
                return (null, new Exception($"Unexpected status code: {response.StatusCode}"));
            }
            catch (Exception ex)
            {
                return (null, ex);
            }
        }

        public async Task<(Dictionary<string, string> Image, Exception Error)> GenerateImagePromptAsync(JsonElement prompt)
        {
            string requestId = Guid.NewGuid().ToString();
            try
            {
                // Queue the prompt
                var (queueResponse, queueError) = await QueuePromptAsync(requestId, prompt);
                if (queueError != null)
                {
                    _logger?.LogError($"Queue prompt failed: {queueError}");
                    return (null, queueError);
                }

                if (!queueResponse.HasValue || !queueResponse.Value.TryGetProperty("prompt_id", out var promptIdElement))
                {
                    return (null, new Exception("Failed to retrieve 'prompt_id'"));
                }
                string promptId = promptIdElement.GetString();

                // Kiểm tra history định kỳ mỗi 10 giây, tối đa 18 lần (3 phút)
                _logger?.LogInformation("Checking history periodically every 10 seconds, max 18 attempts (3 minutes)...");

                JsonElement? historyResponse = null;
                Exception historyError = null;
                JsonElement historyElement = default;
                JsonElement outputsElement = default;
                bool dataReady = false;

                for (int attempt = 1; attempt <= 18; attempt++)
                {
                    _logger?.LogInformation($"Attempt {attempt}/18: Getting history...");

                    // Get generation results
                    (historyResponse, historyError) = await GetHistoryAsync(promptId);

                    // Kiểm tra 2 điều kiện
                    if (historyError != null)
                    {
                        _logger?.LogWarning($"Attempt {attempt}: Error fetching history: {historyError}");
                    }
                    else if (!historyResponse.HasValue || !historyResponse.Value.TryGetProperty(promptId, out historyElement))
                    {
                        _logger?.LogWarning($"Attempt {attempt}: No history found for prompt ID");
                    }
                    else
                    {
                        // Dữ liệu đã sẵn sàng - chỉ cần có history với promptId
                        _logger?.LogInformation($"Attempt {attempt}: Data ready!");
                        dataReady = true;
                        break;
                    }

                    // Đợi 10 giây trước khi thử lại (trừ lần cuối)
                    if (attempt < 18)
                    {
                        await Task.Delay(10000); // 10 giây
                    }
                }

                // Kiểm tra kết quả cuối cùng
                if (!dataReady)
                {
                    if (historyError != null)
                    {
                        _logger?.LogError($"Final error fetching history after 18 attempts (3 minutes): {historyError}");
                        return (null, historyError);
                    }

                    if (!historyResponse.HasValue || !historyResponse.Value.TryGetProperty(promptId, out historyElement))
                    {
                        return (null, new Exception("No history found for prompt ID after 18 attempts (3 minutes)."));
                    }
                }

                // Kiểm tra outputs sau khi đã có history
                if (!historyElement.TryGetProperty("outputs", out outputsElement))
                {
                    return (null, new Exception("No outputs found in history."));
                }

                _logger?.LogInformation("Extracting images from history");
                // Extract images
                var generatedImages = new List<Dictionary<string, string>>();
                foreach (var nodeOutput in outputsElement.EnumerateObject())
                {
                    if (nodeOutput.Value.TryGetProperty("images", out var imagesElement))
                    {
                        var firstOutputImage = imagesElement.EnumerateArray()
                            .FirstOrDefault(image =>
                                image.TryGetProperty("type", out var typeElement) &&
                                typeElement.GetString() == "output");

                        if (firstOutputImage.ValueKind != JsonValueKind.Undefined)
                        {
                            string filename = firstOutputImage.GetProperty("filename").GetString();
                            string subfolder = firstOutputImage.GetProperty("subfolder").GetString();
                            string type = firstOutputImage.GetProperty("type").GetString();

                            var (imageData, error) = await GetImageAsync(filename, subfolder, type);
                            if (error == null && imageData != null)
                            {
                                string imageBase64 = Convert.ToBase64String(imageData);
                                generatedImages.Add(new Dictionary<string, string>
                                {
                                    { "image_base64", imageBase64 }
                                });
                                
                                break;
                            }
                        }
                    }
                }

                _logger?.LogInformation($"Found {generatedImages.Count} images");

                if (generatedImages.Any() == false)
                {
                    return (null, new Exception("No images were generated."));
                }

                return (generatedImages.FirstOrDefault(), null);
            }
            catch (Exception ex)
            {
                _logger?.LogError($"Unexpected error during generation: {ex}");
                return (null, ex);
            }
        }

        public async Task<JsonElement?> PostUploadFileAsync(string filePath, string uploadName = null)
        {
            string url = $"{_baseUrl}/upload/image";
            try
            {
                using var fileStream = new FileStream(filePath, FileMode.Open, FileAccess.Read);
                using var content = new MultipartFormDataContent();

                string filename = uploadName ?? Path.GetFileName(filePath);
                var fileContent = new StreamContent(fileStream);

                content.Add(fileContent, "image", filename);

                var response = await _httpClient.PostAsync(url, content);
                if (response.IsSuccessStatusCode)
                {
                    string responseContent = await response.Content.ReadAsStringAsync();
                    return JsonDocument.Parse(responseContent).RootElement;
                }
                else
                {
                    _logger?.LogError($"Upload failed with status {response.StatusCode}");
                    return null;
                }
            }
            catch (Exception ex)
            {
                _logger?.LogError($"Failed to upload image: {ex}");
                return null;
            }
        }
    }
}