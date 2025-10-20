using Microsoft.AspNetCore.Http;

namespace CoreV2.Application.Services
{
    public interface IS3Service
    {
        /// <summary>
        /// Upload file to S3
        /// </summary>
        Task<string> UploadFileAsync(IFormFile file, string? subPath = null, string? fileName = null, CancellationToken cancellationToken = default);

        /// <summary>
        /// Get presigned url file
        /// </summary>
        Task<string> GetPresignedUrlAsync(string key, int? expiresInDays = 7, CancellationToken cancellationToken = default);

        /// <summary>
        /// Get direct url file (presigned URL with optional TTL and download filename)
        /// </summary>
        string GetDirectUrlAsync(string key, TimeSpan? ttl = null, string? downloadAsFileName = null);

        /// <summary>
        /// Get public URL for Backblaze B2 (no presigning required)
        /// </summary>
        string GetPublicUrlAsync(string key);

        /// <summary>
        /// Get prefix url for Backblaze B2
        /// </summary>
        string GetPrefixUrl();

        /// <summary>
        /// Get Friendly Url
        /// </summary>
        string GetFriendlyUrl(string key, CancellationToken cancellationToken = default);
    }
}