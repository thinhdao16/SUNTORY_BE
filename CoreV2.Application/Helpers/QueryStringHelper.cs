using System;
using System.Reflection;
using System.Web;

namespace CoreV2.Application.Helpers
{
	public static class QueryStringHelper
	{
        // Hàm chuyển PascalCase thành camelCase
        //private static string ToCamelCase(string input)
        //{
        //    if (string.IsNullOrEmpty(input) || char.IsLower(input[0]))
        //        return input;

        //    return char.ToLower(input[0]) + input.Substring(1);
        //}

        private static string ToSnakeCase(string input)
        {
            if (string.IsNullOrEmpty(input))
                return input;

            return string.Concat(input.Select((ch, i) =>
                i > 0 && char.IsUpper(ch) ? "_" + char.ToLower(ch) : char.ToLower(ch).ToString()));
        }

        public static string ToQueryString(object obj)
        {
            if (obj == null)
                return string.Empty;

            var properties = obj.GetType()
                                .GetProperties(BindingFlags.Public | BindingFlags.Instance)
                                .Select(p =>
                                {
                                    var value = p.GetValue(obj);

                                    // Loại bỏ các giá trị null, chuỗi rỗng, số 0, hoặc danh sách rỗng
                                    if (value == null ||
                                        (value is string str && string.IsNullOrWhiteSpace(str)) ||
                                        (value is int intValue && intValue == 0) ||
                                        (value is long longValue && longValue == 0L) ||
                                        (value is decimal decimalValue && decimalValue == 0M) ||
                                        (value is double doubleValue && Math.Abs(doubleValue) < double.Epsilon) ||
                                        (value is IEnumerable<object> enumerable && !enumerable.Cast<object>().Any()))
                                    {
                                        return null;
                                    }

                                    // Xử lý danh sách (List<int> hoặc List<string>)
                                    if (value is IEnumerable<int> intList)
                                    {
                                        if (!intList.Any()) return null; // Loại bỏ danh sách rỗng
                                        return $"{ToSnakeCase(p.Name)}={string.Join(",", intList)}";
                                    }
                                    else if (value is IEnumerable<string> stringList)
                                    {
                                        if (!stringList.Any()) return null; // Loại bỏ danh sách rỗng
                                        return $"{ToSnakeCase(p.Name)}={string.Join(",", stringList)}";
                                    }

                                    // Xử lý các giá trị khác (DateTime, bool, v.v.)
                                    return $"{ToSnakeCase(p.Name)}={HttpUtility.UrlEncode(value.ToString())}";
                                })
                                .Where(p => p != null); // Loại bỏ các giá trị null

            return string.Join("&", properties);
        }
    }
}

