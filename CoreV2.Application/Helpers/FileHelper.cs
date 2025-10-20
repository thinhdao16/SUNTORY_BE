using CoreV2.Domain.Constants;
using static CoreV2.Domain.Constants.AppEnums;

namespace CoreV2.Application.Helpers
{
    public static class FileHelper
    {
        /// <summary>
        /// Xác định loại file dựa trên extension
        /// </summary>
        /// <param name="fileName">Tên file cần xác định loại</param>
        /// <returns>Loại file theo ChatAttachmentType enum</returns>
        public static int GetFileTypeFromExtension(string fileName)
        {
            if (string.IsNullOrEmpty(fileName))
                return Convert.ToInt32(ChatAttachmentType.File);

            var extension = Path.GetExtension(fileName).ToLowerInvariant();

            // Image extensions
            var imageExtensions = new[] { ".jpg", ".jpeg", ".png", ".gif", ".bmp", ".webp", ".svg", ".ico" };
            if (imageExtensions.Contains(extension))
                return Convert.ToInt32(ChatAttachmentType.Image);

            // Video extensions
            var videoExtensions = new[] { ".mp4", ".avi", ".mov", ".mkv", ".wmv", ".flv", ".webm", ".m4v", ".3gp" };
            if (videoExtensions.Contains(extension))
                return Convert.ToInt32(ChatAttachmentType.Video);

            // Audio extensions
            var audioExtensions = new[] { ".mp3", ".wav", ".flac", ".aac", ".ogg", ".wma", ".m4a", ".opus" };
            if (audioExtensions.Contains(extension))
                return Convert.ToInt32(ChatAttachmentType.Audio);

            // Default to File for everything else
            return Convert.ToInt32(ChatAttachmentType.File);
        }

        /// <summary>
        /// Kiểm tra xem file có phải là hình ảnh không
        /// </summary>
        /// <param name="fileName">Tên file cần kiểm tra</param>
        /// <returns>True nếu là hình ảnh</returns>
        public static bool IsImageFile(string fileName)
        {
            if (string.IsNullOrEmpty(fileName))
                return false;

            var extension = Path.GetExtension(fileName).ToLowerInvariant();
            var imageExtensions = new[] { ".jpg", ".jpeg", ".png", ".gif", ".bmp", ".webp", ".svg", ".ico" };
            return imageExtensions.Contains(extension);
        }

        /// <summary>
        /// Kiểm tra xem file có phải là video không
        /// </summary>
        /// <param name="fileName">Tên file cần kiểm tra</param>
        /// <returns>True nếu là video</returns>
        public static bool IsVideoFile(string fileName)
        {
            if (string.IsNullOrEmpty(fileName))
                return false;

            var extension = Path.GetExtension(fileName).ToLowerInvariant();
            var videoExtensions = new[] { ".mp4", ".avi", ".mov", ".mkv", ".wmv", ".flv", ".webm", ".m4v", ".3gp" };
            return videoExtensions.Contains(extension);
        }

        /// <summary>
        /// Kiểm tra xem file có phải là audio không
        /// </summary>
        /// <param name="fileName">Tên file cần kiểm tra</param>
        /// <returns>True nếu là audio</returns>
        public static bool IsAudioFile(string fileName)
        {
            if (string.IsNullOrEmpty(fileName))
                return false;

            var extension = Path.GetExtension(fileName).ToLowerInvariant();
            var audioExtensions = new[] { ".mp3", ".wav", ".flac", ".aac", ".ogg", ".wma", ".m4a", ".opus" };
            return audioExtensions.Contains(extension);
        }

        /// <summary>
        /// Lấy extension của file
        /// </summary>
        /// <param name="fileName">Tên file</param>
        /// <returns>Extension của file (bao gồm dấu chấm)</returns>
        public static string GetFileExtension(string fileName)
        {
            if (string.IsNullOrEmpty(fileName))
                return string.Empty;

            return Path.GetExtension(fileName).ToLowerInvariant();
        }

        /// <summary>
        /// Lấy tên file không có extension
        /// </summary>
        /// <param name="fileName">Tên file đầy đủ</param>
        /// <returns>Tên file không có extension</returns>
        public static string GetFileNameWithoutExtension(string fileName)
        {
            if (string.IsNullOrEmpty(fileName))
                return string.Empty;

            return Path.GetFileNameWithoutExtension(fileName);
        }
    }
} 