using System;

namespace CoreV2.Application.Helpers
{
    public static class DateTimeHelper
    {
        /// <summary>
        /// Chuyển đổi DateTime về Local time cho AutoMapper
        /// </summary>
        /// <param name="dateTime">DateTime cần chuyển đổi</param>
        /// <returns>DateTime với Kind = Local hoặc null nếu input là null</returns>
        public static DateTime? ToLocalTime(DateTime? dateTime)
        {
            return dateTime.HasValue ? DateTime.SpecifyKind(dateTime.Value, DateTimeKind.Local) : null;
        }

        /// <summary>
        /// Chuyển đổi DateTime về Local time cho AutoMapper (non-nullable)
        /// </summary>
        /// <param name="dateTime">DateTime cần chuyển đổi</param>
        /// <returns>DateTime với Kind = Local</returns>
        public static DateTime ToLocalTime(DateTime dateTime)
        {
            return DateTime.SpecifyKind(dateTime, DateTimeKind.Local);
        }
    }
} 