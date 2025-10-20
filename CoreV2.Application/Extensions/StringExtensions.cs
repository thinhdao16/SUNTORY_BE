using System.Globalization;
using System.Text;

namespace CoreV2.Application.Extensions
{
    public static class StringExtensions
    {
        public static string ToCamelCase(this string str) =>
            string.IsNullOrEmpty(str) || str.Length < 2
                ? str.ToLowerInvariant()
                : char.ToLowerInvariant(str[0]) + str.Substring(1);

        /// <summary>
        /// Loại bỏ dấu tiếng Việt khỏi chuỗi
        /// </summary>
        /// <param name="text">Chuỗi cần loại bỏ dấu</param>
        /// <returns>Chuỗi không dấu</returns>
        public static string RemoveDiacritics(this string text)
        {
            if (string.IsNullOrEmpty(text))
                return text;

            var normalizedString = text.Normalize(NormalizationForm.FormD);
            var stringBuilder = new StringBuilder();

            foreach (var c in normalizedString)
            {
                var unicodeCategory = CharUnicodeInfo.GetUnicodeCategory(c);
                if (unicodeCategory != UnicodeCategory.NonSpacingMark)
                {
                    stringBuilder.Append(c);
                }
            }

            // Xử lý riêng ký tự đ/Đ (Riêng đ và Đ là một ký tự riêng trong Unicode, → nên Normalize không làm gì cả, dẫn đến phải thay thế thủ công)
            stringBuilder.Replace('đ', 'd')
                .Replace('Đ', 'D');

            return stringBuilder.ToString().Normalize(NormalizationForm.FormC);
        }

        /// <summary>
        /// Kiểm tra chuỗi có chứa keyword không dấu (không phân biệt hoa thường)
        /// </summary>
        /// <param name="source">Chuỗi nguồn</param>
        /// <param name="keyword">Từ khóa tìm kiếm</param>
        /// <returns>True nếu chứa keyword</returns>
        public static bool ContainsIgnoreDiacritics(this string source, string keyword)
        {
            if (string.IsNullOrEmpty(source) || string.IsNullOrEmpty(keyword))
                return false;

            var normalizedSource = source.RemoveDiacritics().ToLowerInvariant();
            var normalizedKeyword = keyword.RemoveDiacritics().ToLowerInvariant();

            return normalizedSource.Contains(normalizedKeyword);
        }
    }
}

