using CoreV2.Application.Services;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using Amazon.S3;
using CoreV2.Domain.Models.S3;
using Microsoft.Extensions.Options;
using Amazon.S3.Model;
using CoreV2.Domain.Constants;

namespace CoreV2.Infrastructure.Services
{
    public class S3Service : IS3Service
    {
        private readonly ILogger<S3Service> _logger;
        private readonly IAmazonS3 _s3Client;
        private readonly S3ConfigModel _config;

        public S3Service(ILogger<S3Service> logger, IAmazonS3 s3Client, IOptions<S3ConfigModel> config)
        {
            _logger = logger;
            _s3Client = s3Client;
            _config = config.Value;
        }

        public async Task<string> UploadFileAsync(IFormFile file, string? subPath = null, string? fileName = null, CancellationToken cancellationToken = default)
        {
            try
            {
                string key = string.Empty;
                if (string.IsNullOrEmpty(subPath)){
                    key = $"{Constants.S3Prefix}/{fileName}";
                }else{
                    key = $"{Constants.S3Prefix}/{subPath}/{fileName}";
                }
                var request = new PutObjectRequest
                {
                    BucketName = _config.BucketName,
                    Key = key,
                    InputStream = file.OpenReadStream(),
                    ContentType = file.ContentType,
                };

                var response = await _s3Client.PutObjectAsync(request, cancellationToken);

                if (response.HttpStatusCode != System.Net.HttpStatusCode.OK)
                {
                    _logger.LogError($"Failed to upload file to S3: {response.HttpStatusCode}");
                }
                return key;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error uploading file to S3: {ex.Message}");
                throw;
            }
        }

        public async Task<string> GetPresignedUrlAsync(string key, int? expiresInDay = 7, CancellationToken cancellationToken = default)
        {
            try
            {
                var request = new GetPreSignedUrlRequest
                {
                    BucketName = _config.BucketName,
                    Key = key,
                    Expires = DateTime.UtcNow.AddDays(expiresInDay.Value)
                };

                var response = await _s3Client.GetPreSignedURLAsync(request);

                if (string.IsNullOrEmpty(response))
                {
                    _logger.LogError($"Failed to get presigned url from S3: {response}");
                }
                return response;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error getting presigned url from S3: {ex.Message}");
                throw;
            }
        }

        public string GetDirectUrlAsync(string key, TimeSpan? ttl = null, string? downloadAsFileName = null)
        {
            try
            {
                var request = new GetPreSignedUrlRequest
                {
                    BucketName = _config.BucketName,
                    Key = key,
                    Expires = DateTime.UtcNow.Add(ttl ?? TimeSpan.FromDays(7)),
                    Verb = HttpVerb.GET,
                    Protocol = Protocol.HTTPS,
                };

                // Tuỳ chọn: ép tên file khi tải về
                if (!string.IsNullOrEmpty(downloadAsFileName))
                {
                    request.ResponseHeaderOverrides = new ResponseHeaderOverrides
                    {
                        ContentDisposition = $"attachment; filename=\"{downloadAsFileName}\""
                    };
                }

                var directUrl = _s3Client.GetPreSignedURL(request);
                
                _logger.LogInformation($"Generated direct URL for key {key}: {directUrl}");
                return directUrl;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error generating direct url for key {key}: {ex.Message}");
                throw;
            }
        }

        public string GetPublicUrlAsync(string key)
        {
            try
            {
                // Với Backblaze B2, public URL có dạng: https://f005.backblazeb2.com/file/
                var serviceUrl = _config.BlobUrl.TrimEnd('/');
                var bucketName = _config.BucketName;
                
                // Loại bỏ service URL prefix để lấy domain gốc
                var uri = new Uri(serviceUrl);
                var baseUrl = $"https://{uri.Host}";
                
                var publicUrl = $"{baseUrl}/file/{bucketName}/{key}";
                
                return publicUrl;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error generating public url for key {key}: {ex.Message}");
                throw;
            }
        }

        public string GetPrefixUrl()
        {
            try
            {
                // Với Backblaze B2, public URL có dạng: https://f005.backblazeb2.com/file/
                var serviceUrl = _config.BlobUrl.TrimEnd('/');
                var bucketName = _config.BucketName;
                
                // Loại bỏ service URL prefix để lấy domain gốc
                var uri = new Uri(serviceUrl);
                var baseUrl = $"https://{uri.Host}";
                
                var prefixUrl = $"{baseUrl}/file/{bucketName}";
                
                return prefixUrl;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error generating prefix url: {ex.Message}");
                throw;
            }
        }

        public string GetFriendlyUrl(string key, CancellationToken cancellationToken = default)
        {
            try
            {
                return $"{_config.ServiceUrl}/{_config.BucketName}/{key}";
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error getting url from S3: {ex.Message}");
                throw;
            }
        }
    }
}