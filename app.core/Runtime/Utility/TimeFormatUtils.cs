using System;

namespace Utils
{
    /// <summary>
    /// Centralizes presentation formatting for timestamps and DateTime values.
    /// TimeUtils owns timestamp semantics; this type owns string formats.
    /// </summary>
    public static class TimeFormatUtils
    {
        public const string DateTimeSecond = "yyyy-MM-dd HH:mm:ss";
        public const string DateTimeMinute = "yyyy-MM-dd HH:mm";
        public const string DateOnly = "yyyy-MM-dd";
        public const string TimeSecond = "HH:mm:ss";
        public const string TimeMinute = "HH:mm";

        public static string FormatServerLocal(long timestamp, string format = DateTimeSecond)
        {
            return TimeUtils.ServerTimestampToDateTime(timestamp).ToString(format);
        }

        public static string FormatDateTime(long timestamp)
        {
            return FormatServerLocal(timestamp, DateTimeSecond);
        }

        public static string FormatDateTimeMinute(long timestamp)
        {
            return FormatServerLocal(timestamp, DateTimeMinute);
        }

        public static string FormatDate(long timestamp)
        {
            return FormatServerLocal(timestamp, DateOnly);
        }

        public static string FormatTime(long timestamp)
        {
            return FormatServerLocal(timestamp, TimeSecond);
        }

        public static string FormatTimeMinute(long timestamp)
        {
            return FormatServerLocal(timestamp, TimeMinute);
        }

        public static string Format(DateTime dateTime, string format = DateTimeSecond)
        {
            return dateTime.ToString(format);
        }
    }
}
