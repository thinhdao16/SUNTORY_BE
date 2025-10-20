using System;
using System.Web;
using CoreV2.Domain.Constants;
using CoreV2.Application.Services;

namespace CoreV2.Application.Helpers
{
	public static class UrlHelperExtensions
	{
		public static string AddQuery(this string url, Dictionary<string, string> paramData)
		{
            if(paramData == null || paramData.Count() == 0)
            {
                return url;
            }

            var uriBuilder = new UriBuilder(url);
            var query = HttpUtility.ParseQueryString(uriBuilder.Query);

            foreach(var item in paramData)
            {
                query[item.Key] = item.Value;
            }

            uriBuilder.Query = query.ToString();
            return uriBuilder.ToString();
        }
	}

	public class UrlHelper
	{
		private readonly IS3Service _s3Service;

		public UrlHelper(IS3Service s3Service)
		{
			_s3Service = s3Service;
		}

        /// <summary>
        /// Tạo URL đầy đủ cho file chat storage
        /// </summary>
        /// <param name="baseUrl">Base URL của ứng dụng</param>
        /// <param name="fileName">Tên file</param>
        /// <returns>URL đầy đủ cho file chat storage</returns>
        public string BuildFileChatStorageUrl(string baseUrl, string fileName)
        {
            if (string.IsNullOrEmpty(baseUrl) || string.IsNullOrEmpty(fileName))
                return string.Empty;

            string prefixUrlS3 = _s3Service.GetPrefixUrl();

            // Kiểm tra nếu file được lưu trữ ở S3
            if (fileName.Contains(Constants.S3Prefix))
            {
                // Kiểm tra nếu fileName đã có prefix đầy đủ thì không thêm vào nữa
                if (fileName.StartsWith(prefixUrlS3))
                    return fileName;
                
                // Nếu không có prefix đầy đủ thì mới thêm vào
                if (!fileName.StartsWith(prefixUrlS3))
                    return _s3Service.GetPublicUrlAsync(fileName);
                
                return fileName;
            }

            // Đảm bảo baseUrl không kết thúc bằng dấu '/'
            var cleanBaseUrl = baseUrl.TrimEnd('/');
            var fullPrefix = $"{cleanBaseUrl}{Constants.FileChatStorage}";
            
            // Kiểm tra nếu fileName đã có prefix đầy đủ thì không thêm vào nữa
            if (fileName.StartsWith(fullPrefix))
                return fileName;
            
            // Nếu không có fullPrefix thì mới thêm vào
            if (!fileName.StartsWith(fullPrefix))
                return $"{fullPrefix}{fileName}";
            
            return fileName;
        }

        /// <summary>
        /// Tạo URL đầy đủ cho avatar storage
        /// </summary>
        /// <param name="baseUrl">Base URL của ứng dụng</param>
        /// <param name="avatarFileName">Tên file avatar</param>
        /// <returns>URL đầy đủ cho avatar storage</returns>
        public string BuildAvatarStorageUrl(string baseUrl, string avatarFileName)
        {
            if (string.IsNullOrEmpty(baseUrl) || string.IsNullOrEmpty(avatarFileName))
                return string.Empty;

            string prefixUrlS3 = _s3Service.GetPrefixUrl();

            // Kiểm tra nếu file được lưu trữ ở S3
            if (avatarFileName.Contains(Constants.S3Prefix))
            {
                // Kiểm tra nếu avatarFileName đã có prefix đầy đủ thì không thêm vào nữa
                if (avatarFileName.StartsWith(prefixUrlS3))
                    return avatarFileName;
                
                // Nếu không có prefix đầy đủ thì mới thêm vào
                if (!avatarFileName.StartsWith(prefixUrlS3))
                    return _s3Service.GetPublicUrlAsync(avatarFileName);
                
                return avatarFileName;
            }

            // Đảm bảo baseUrl không kết thúc bằng dấu '/'
            var cleanBaseUrl = baseUrl.TrimEnd('/');
            var fullPrefix = $"{cleanBaseUrl}{Constants.AvatarStorage}";
            
            // Kiểm tra nếu avatarFileName đã có prefix đầy đủ thì không thêm vào nữa
            if (avatarFileName.StartsWith(fullPrefix))
                return avatarFileName;
            
            // Nếu không có fullPrefix thì mới thêm vào
            if (!avatarFileName.StartsWith(fullPrefix))
                return $"{fullPrefix}{avatarFileName}";
            
            return avatarFileName;
        }

        /// <summary>
        /// Tạo URL đầy đủ cho organization storage
        /// </summary>
        /// <param name="baseUrl">Base URL của ứng dụng</param>
        /// <param name="logoFileName">Tên file logo</param>
        /// <returns>URL đầy đủ cho organization storage</returns>
        public string BuildOrganizationStorageUrl(string baseUrl, string logoFileName)
        {
            if (string.IsNullOrEmpty(baseUrl) || string.IsNullOrEmpty(logoFileName))
                return string.Empty;

            string prefixUrlS3 = _s3Service.GetPrefixUrl();

            // Kiểm tra nếu file được lưu trữ ở S3
            if (logoFileName.Contains(Constants.S3Prefix))
            {
                // Kiểm tra nếu logoFileName đã có prefix đầy đủ thì không thêm vào nữa
                if (logoFileName.StartsWith(prefixUrlS3))
                    return logoFileName;
                
                // Nếu không có prefix đầy đủ thì mới thêm vào
                if (!logoFileName.StartsWith(prefixUrlS3))
                    return _s3Service.GetPublicUrlAsync(logoFileName);
                
                return logoFileName;
            }

            // Đảm bảo baseUrl không kết thúc bằng dấu '/'
            var cleanBaseUrl = baseUrl.TrimEnd('/');
            var fullPrefix = $"{cleanBaseUrl}{Constants.OrganizationStorage}";
            
            // Kiểm tra nếu logoFileName đã có prefix đầy đủ thì không thêm vào nữa
            if (logoFileName.StartsWith(fullPrefix))
                return logoFileName;
            
            // Nếu không có fullPrefix thì mới thêm vào
            if (!logoFileName.StartsWith(fullPrefix))
                return $"{fullPrefix}{logoFileName}";
            
            return logoFileName;
        }

        /// <summary>
        /// Tạo URL đầy đủ cho health documents storage
        /// </summary>
        /// <param name="baseUrl">Base URL của ứng dụng</param>
        /// <param name="documentFileName">Tên file tài liệu sức khỏe</param>
        /// <returns>URL đầy đủ cho health documents storage</returns>
        public string BuildHealthDocumentsStorageUrl(string baseUrl, string documentFileName)
        {
            if (string.IsNullOrEmpty(baseUrl) || string.IsNullOrEmpty(documentFileName))
                return string.Empty;

            string prefixUrlS3 = _s3Service.GetPrefixUrl();

            // Kiểm tra nếu file được lưu trữ ở S3
            if (documentFileName.Contains(Constants.S3Prefix))
            {
                // Kiểm tra nếu documentFileName đã có prefix đầy đủ thì không thêm vào nữa
                if (documentFileName.StartsWith(prefixUrlS3))
                    return documentFileName;
                
                // Nếu không có prefix đầy đủ thì mới thêm vào
                if (!documentFileName.StartsWith(prefixUrlS3))
                    return _s3Service.GetPublicUrlAsync(documentFileName);
                
                return documentFileName;
            }

            // Đảm bảo baseUrl không kết thúc bằng dấu '/'
            var cleanBaseUrl = baseUrl.TrimEnd('/');
            var fullPrefix = $"{cleanBaseUrl}{Constants.HealthDocumentsStorage}";
            
            // Kiểm tra nếu documentFileName đã có prefix đầy đủ thì không thêm vào nữa
            if (documentFileName.StartsWith(fullPrefix))
                return documentFileName;
            
            // Nếu không có fullPrefix thì mới thêm vào
            if (!documentFileName.StartsWith(fullPrefix))
                return $"{fullPrefix}{documentFileName}";
            
            return documentFileName;
        }
	}
}

