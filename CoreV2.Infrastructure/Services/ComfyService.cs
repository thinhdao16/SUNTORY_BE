using System.Text.Json;
using CoreV2.Application.Services;
using CoreV2.Infrastructure.Services.External;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;

namespace CoreV2.Infrastructure.Services
{
    public class ComfyService : IComfyService
    {
        private readonly ComfyUIApi _comfyUI;
        private readonly IS3Service _s3Service;
        private readonly ILogger<ComfyService> _logger;

        public ComfyService(ComfyUIApi comfyUI, IS3Service s3Service, ILogger<ComfyService> logger)
        {
            _comfyUI = comfyUI;
            _s3Service = s3Service;
            _logger = logger;
        }

        public async Task<string> GenerateImageAsync(string prompt)
        {
            try
            {
                var jsonFilePath = GetFeatureFilePath("comfyui/food_api.json");
                if (!File.Exists(jsonFilePath))
                {
                    _logger.LogError($"File not found: {jsonFilePath}");
                }

                // Read file JSON
                string jsonContent = await File.ReadAllTextAsync(jsonFilePath);

                // Replace prompt text at node 24
                var startIndex = jsonContent.IndexOf("\"text\": \"", jsonContent.IndexOf("\"24\":"));
                if (startIndex != -1)
                {
                    startIndex += 9; // Skip "\"text\": \""
                    var endIndex = jsonContent.IndexOf("\"", startIndex);

                    if (endIndex != -1)
                    {
                        // Replace text
                        var modifiedJson = jsonContent.Substring(0, startIndex) +
                                         prompt.Replace("\"", "\\\"") +
                                         jsonContent.Substring(endIndex);

                        var jsonElement = JsonSerializer.Deserialize<JsonElement>(modifiedJson);
                        var (images, error) = await _comfyUI.GenerateImagePromptAsync(jsonElement);

                        if (error != null)
                        {
                            _logger.LogError(error, "Error generating image with custom prompt");
                            return null;
                        }

                        // Decode base64 (support data URI prefix)
                        var base64 = images.ContainsKey("image_base64") ? images["image_base64"] : null;
                        if (string.IsNullOrWhiteSpace(base64))
                        {
                            _logger.LogError("image_base64 is empty");
                            return null;
                        }
                        var commaIdx = base64.IndexOf(',');
                        var pureBase64 = commaIdx >= 0 ? base64[(commaIdx + 1)..] : base64;
                        var bytes = Convert.FromBase64String(pureBase64);

                        using var stream = new MemoryStream(bytes);
                        stream.Position = 0;

                        // Build a proper file name and content type
                        var fileName = $"generated_{Guid.NewGuid():N}.png";
                        var formData = new FormFile(stream, 0, bytes.Length, "image", fileName)
                        {
                            Headers = new HeaderDictionary(),
                            ContentType = "image/png"
                        };

                        // Upload to S3
                        var s3Key = await _s3Service.UploadFileAsync(formData);
                        if (string.IsNullOrWhiteSpace(s3Key))
                        {
                            _logger.LogError("Upload to S3 failed: empty key");
                            return null;
                        }

                        var imageUrl = _s3Service.GetFriendlyUrl(s3Key);
                        if (string.IsNullOrWhiteSpace(imageUrl))
                        {
                            _logger.LogError("Error getting image url");
                            return null;
                        }

                        return imageUrl;
                    }
                }
                return null;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error generating image");
                throw;
            }
        }

        private string GetFeatureFilePath(string relativePath)
        {
            // Ưu tiên tìm trong thư mục Features của Infrastructure
            string infrastructurePath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Features", relativePath);
            if (File.Exists(infrastructurePath))
            {
                return infrastructurePath;
            }

            // Thử tìm trong thư mục gốc của ứng dụng
            string basePath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, relativePath);
            if (File.Exists(basePath))
            {
                return basePath;
            }

            string legacyPath = Path.Combine("app", "features", relativePath);
            if (File.Exists(legacyPath))
            {
                return legacyPath;
            }
            return infrastructurePath;
        }
    }
}