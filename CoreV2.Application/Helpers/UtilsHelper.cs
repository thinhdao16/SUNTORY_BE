using System;
using System.Reflection;
using System.Text;
using System.Text.Json.Serialization;

namespace CoreV2.Application.Helpers
{
	public class UtilsHelper
	{
        private static readonly Random random = new Random();

        public static DateTime DateNow()
        {
            return DateTime.UtcNow;
        }

        public static string DateStamp()
        {
            return DateTime.Now.ToFileTime().ToString();
        }

        public static string GenerateID()
        {
            return Guid.NewGuid().ToString();
        }

        public static int RandomNumber(int from, int to)
        {
            return random.Next(from, to);
        }

        public static string RandomString(int size = 16, bool lowerCase = false, bool withTimeStamp = false)
        {
            var random = new Random();
            var builder = new StringBuilder(size);
            char offset = lowerCase ? 'a' : 'A';
            const int lettersOffset = 26; // A...Z or a..z: length = 26  

            for (var i = 0; i < size; i++)
            {
                var @char = (char)random.Next(offset, offset + lettersOffset);
                builder.Append(@char);
            }

            var code = lowerCase ? builder.ToString().ToLower() : builder.ToString();

            if(withTimeStamp == true)
            {
                code = UtilsHelper.DateStamp() + code;
            }

            return code;
        }

        public static bool HasProperty(object obj, string propertyName)
        {
            return obj.GetType().GetProperty(propertyName) != null;
        }

        public static T ParseEnum<T>(int value)
        {
            return (T)Enum.ToObject(typeof(T), value);
        }

        public static Dictionary<string, string> ObjectToKeyValuePairs(object obj)
        {
            var dict = new Dictionary<string, string>();

            foreach (PropertyInfo prop in obj.GetType().GetProperties())
            {
                var value = prop.GetValue(obj);

                // Lấy giá trị từ JsonPropertyName
                var jsonPropertyName = prop.GetCustomAttribute<JsonPropertyNameAttribute>()?.Name ?? prop.Name;

                // Bỏ qua các property có giá trị null
                if (value == null) continue;

                // Nếu là danh sách hoặc object con, xử lý riêng
                if (value is List<int> list)
                {
                    for (int i = 0; i < list.Count; i++)
                    {
                        dict.Add($"{jsonPropertyName}[{i}]", list[i].ToString());
                    }
                }
                else if (value.GetType().IsClass && value.GetType() != typeof(string))
                {
                    // Xử lý object con (đệ quy)
                    var subDict = ObjectToKeyValuePairs(value);
                    foreach (var kvp in subDict)
                    {
                        dict.Add($"{jsonPropertyName}.{kvp.Key}", kvp.Value);
                    }
                }
                else
                {
                    dict.Add(jsonPropertyName, value.ToString());
                }
            }

            return dict;
        }

        public static DateTime RandomDate()
        {
            // Ngày và giờ hiện tại
            DateTime now = DateTime.Now;

            // Số giây trong 30 ngày (30 * 24 * 60 * 60)
            int totalSecondsIn30Days = 30 * 24 * 60 * 60;

            // Random số giây trong khoảng từ 0 đến 30 ngày trước
            Random random = new Random();
            int randomSeconds = random.Next(0, totalSecondsIn30Days);

            // Tính ngày và giờ ngẫu nhiên
            DateTime randomDateTime = now.AddSeconds(-randomSeconds);

            return randomDateTime;
        }

        public static string TruncateMetaDescription(string description, int maxLength = 155)
        {
            if (string.IsNullOrEmpty(description))
                return string.Empty;

            if (description.Length <= maxLength)
            {
                return description;
            }

            string truncated = description.Substring(0, maxLength).Trim();
            int lastSpaceIndex = truncated.LastIndexOf(' ');
            if (lastSpaceIndex > 0)
            {
                truncated = truncated.Substring(0, lastSpaceIndex).Trim();
            }

            return truncated;
        }

        public static string GetFileNameFromUrl(string url)
        {
            // Create a Uri instance
            Uri uri = new Uri(url);

            // Use Path.GetFileName to extract the file name
            return Path.GetFileName(uri.LocalPath);
        }
    }
}

