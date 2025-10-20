using System;
using System.Text;

namespace CoreV2.Application.Helpers
{
	public static class MediaHelper
	{
        public static string BuildPath(string basePath, ulong organizationId, string prefix, string filename)
        {
            if (string.IsNullOrEmpty(filename))
            {
                return "";
            }

            var path = Path.Combine(basePath);

            if (organizationId > 0)
            {
                path = Path.Combine(path, $"Organization_{organizationId}");
            }

            if (string.IsNullOrEmpty(prefix))
            {
                path = Path.Combine(path, $"Media");
            }
            else
            {
                path = Path.Combine(path, prefix);
            }

            return Path.Combine(path, filename);
        }

        public static string BuildLink(string baseUrl, ulong organizationId, string prefix, string filename)
        {
            if (string.IsNullOrEmpty(filename))
            {
                return "";
            }

            if (!string.IsNullOrEmpty(filename) && (
                    filename.Contains("http://") || filename.Contains("https://")
                ))
            {
                return filename;
            }

            StringBuilder stringBuilder = new($"{baseUrl}/Upload");

            if(organizationId > 0)
            {
                stringBuilder.Append($"/Organization_{organizationId}");
            }

            if(string.IsNullOrEmpty(prefix))
            {
                stringBuilder.Append($"/Media");
            }
            else
            {
                stringBuilder.Append($"/{prefix}");
            }

            stringBuilder.Append($"/{filename}");

            return stringBuilder.ToString();
        }
    }
}

