using System;
using System.Text;
using UnityEngine;
using UnityEngine.Assertions;

namespace Utils
{
    /// <summary>
    /// 在时间的显示上,如果检测服务器和本地时区不一致.
    /// 时间的显示应该显示的标识时区.否则真的很难理解.
    /// </summary>
    public static class TimeUtils
    {
        internal static class TimeConst
        {
            /// <summary>
            ///1分钟的秒数
            /// </summary>
            public const uint SecondPerMinute = 60;
            /// <summary>
            ///1小时的秒数
            /// </summary>
            public const uint SecondPerHour = 60 * 60;
            /// <summary>
            ///1天的秒数
            /// </summary>
            public const uint SecondPerDay = 60 * 60 * 24;
            /// <summary>
            ///1周的秒数
            /// </summary>
            public const uint SecondPerWeek = 60 * 60 * 24 * 7;
        }

        /// <summary>
        /// 服务器同步过来的时间戳
        /// 和_syncTimeStamp成对出现.
        /// </summary>
        private static long _serverTimestamp = 0;
        /// <summary>
        /// 服务器同步过来的时间点,通过Time.realtimeSinceStartup.误差和帧率相关.
        /// </summary>
        private static float _syncTimestamp = 0f;
        /// <summary>
        /// 服务器时区和本地时区的差值,单位秒.如果服务器时区和本地时区不一致,处理活动就要注意了.
        /// </summary>
        private static int _timeZoneDiffInSecs;

        /// <summary>
        /// 同步时间点的0点: DateTime(dt.Year, dt.Month, dt.Day, 0, 0, 0)
        /// </summary>
        private static DateTime _zeroDt;
        //System.TimeZoneInfo.Local
        private static DateTime _dateLocal1970 = new System.DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Local);
        private static DateTime _serverLocal1970 = new System.DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Local);

        private static TimeZoneInfo _serverZone;
        private static bool _inited = false;
        /// <summary>
        /// 设置服务器时间和时区.如果服务器时区不给,就用本地时区.如果服务器时区和本地时区不一致,处理活动就要注意了.
        /// </summary>
        /// <param name="serverTimeStampInSec">会导致误差应该以毫秒为单位</param>
        /// <param name="zoneDiffInSecs"></param>
        public static void SetServerTimeStamp(long serverTimeStampInSec, int zoneDiffInSecs)
        {
            _inited = true;
            _serverTimestamp = serverTimeStampInSec;
            _syncTimestamp = AppStatus.realtimeSinceStartup;
            
            _serverZone = GetZoneInfo(zoneDiffInSecs);
            _serverLocal1970 = TimeZoneInfo.ConvertTime(_dateLocal1970, _serverZone);
            _timeZoneDiffInSecs = (int)_serverZone.BaseUtcOffset.TotalSeconds - (int)TimeZoneInfo.Local.BaseUtcOffset.TotalSeconds;
            _zeroDt = ServerTimestampToDateTime(serverTimeStampInSec).Date;
        }

        public static TimeZoneInfo GetZoneInfo(int zoneDiffInSecs)
        {
            foreach(var item in TimeZoneInfo.GetSystemTimeZones())
            {
                if ((int)item.BaseUtcOffset.TotalSeconds == zoneDiffInSecs)
                {
                    return item;
                }
            }

            var hours = zoneDiffInSecs / 3600;
            var minutes = (zoneDiffInSecs % 3600) / 60;
            var timeSpan = new TimeSpan(hours, minutes, 0);
            Assert.AreEqual(0, minutes);
            Assert.IsTrue(hours >= 0 && hours <= 23);
            return TimeZoneInfo.CreateCustomTimeZone($"UTC{timeSpan}", timeSpan, $"UTC{timeSpan}", $"UTC{timeSpan}");
        }

        public static DateTime GetLocal1970() => _dateLocal1970;
        public static DateTime GetServer1970() => _serverLocal1970;
        public static TimeZoneInfo GetServerZone() => _serverZone;
        /// <summary>服务器时间. </summary>
        public static DateTime ServerDateTime => ServerTimestampToDateTime(ServerTimestamp);

        /// <summary>
        /// 服务器时间戳转化为服务器时间.
        /// 这里明显有时区问题.导致难以理解.如果服务器时区和本地时区不一致,处理活动就要注意了.
        /// </summary>
        /// <param name="serverTS"></param>
        /// <returns></returns>
        public static DateTime ServerTimestampToDateTime(long serverTS, bool useLocal = true)
        {
            if (useLocal)
            {
                return _dateLocal1970.AddSeconds(serverTS + _timeZoneDiffInSecs);
            }
            else
            {
                return TimeZoneInfo.ConvertTime(_serverLocal1970.AddSeconds(serverTS), _serverZone);
            }
        }

        /// <summary>
        /// 当前服务器时间.
        /// 误差在两帧.
        /// </summary>
        public static long ServerTimestamp => _inited ?
             (long)(AppStatus.realtimeSinceStartup - _syncTimestamp) + _serverTimestamp
            : GetServerTimestamp(DateTime.Now);

        #region 计算服务器时间戳的工具方法
        public static long GetServerTimestampFromHMS(int h = 0, int m = 0, int s = 0)
        {
            if (h >= 24 || h < 0) h = 0;
            if (m >= 60 || m < 0) m = 0;
            if (s >= 60 || s < 0) s = 0;
            var tmpData = ServerDateTime;
            return GetServerTimestamp(new DateTime(tmpData.Year, tmpData.Month, tmpData.Day, h, m, s, DateTimeKind.Local));
        }

        /// <summary>
        /// 自零点后经历了多少分钟
        /// </summary>
        /// <param name="min"></param>
        /// <returns></returns>
        public static long GetServerTimeStampFromMinutes(int min)
        {
            var temp = GetServerTimestamp(_zeroDt);
            return temp + min * 60;
        }

        /// <summary>
        /// 通过本地时间计算服务器时间戳.
        /// </summary>
        /// <param name="localTS"></param>
        /// <returns></returns>
        public static long GetServerTimestamp(DateTime localTS)
        {
            TimeSpan ts = localTS - _dateLocal1970;
            return Convert.ToInt64(ts.TotalSeconds) - _timeZoneDiffInSecs;
        }
        #endregion

        public static float GetRealTimeSinceStartup(long serverTS)
        {
            return (serverTS - _serverTimestamp) + _syncTimestamp;
        }

        /// <summary>
        /// 根据服务器时间返回当前是星期几
        /// 第几天（1是周一，0是周日）
        /// </summary>
        /// <returns></returns>
        public static int GetDayOfWeekByServerTime()
        {
            return (int)ServerDateTime.DayOfWeek;
        }

        /// <summary>
        /// 获取即将到来的最近一次t点的时间戳
        /// </summary>
        /// <param name="hour"></param>
        /// <returns></returns>
        public static long GetNextDayTimestamp(int hour)
        {
            //当前日期
            var cdate = ServerTimestampToDateTime(ServerTimestamp);
            //今日t点
            var stamp = ServerTimestamp - cdate.Hour * 3600 - cdate.Minute * 60 - cdate.Second + hour * 3600;
            if (ServerTimestamp >= stamp)
            {
                stamp += 24 * 3600;
            }
            return stamp;
        }

        /// <summary>
        /// beginTS时间的这天的hour点的ts
        /// 如果要计算下一天只需要加上TimeSpan.FromDays(1).TotalSeconds
        /// </summary>
        /// <param name="beginServerTS"></param>
        /// <returns></returns>
        public static long GetHourOfDayTS(long beginServerTS, int hour = 0)
        {
            var startDay = TimeUtils.ServerTimestampToDateTime(beginServerTS);//开始的日期;
            return beginServerTS - (long)startDay.TimeOfDay.TotalSeconds + (long)TimeSpan.FromHours(hour).TotalSeconds;
        }

        /// <summary>
        /// 当月开始的时间
        /// </summary>
        /// <param name="beginServerTS"></param>
        /// <returns></returns>
        public static long GetBeginOfMonthTS(long beginServerTS)
        {
            var date = ServerTimestampToDateTime(beginServerTS);
            var beginOfMonth = new DateTime(date.Year, date.Month, 1);
            return beginServerTS + (long)(beginOfMonth - date).TotalSeconds;
        }

        /// <summary>
        /// 当月结束的时间
        /// </summary>
        /// <param name="beginTS"></param>
        /// <returns></returns>
        public static long GetEndOfMonthTS(long beginTS)
        {
            var date = ServerTimestampToDateTime(beginTS);
            int daysInMonth = DateTime.DaysInMonth(date.Year, date.Month);
            DateTime endOfMonth = new DateTime(date.Year, date.Month, daysInMonth);
            return beginTS + (long)(endOfMonth - date).TotalSeconds;
        }

        /// <summary>
        /// 当星期的开始时间
        /// </summary>
        /// <param name="beginTS"></param>
        /// <returns></returns>
        public static long GetWeekBegin(long currentTS)
        {
            var date = TimeUtils.ServerTimestampToDateTime(currentTS);
            var weekBegin = (int)date.DayOfWeek == 0 ? 7 : (int)date.DayOfWeek;
            long startWeekTS = currentTS - (int)date.TimeOfDay.TotalSeconds - (weekBegin - 1) * TimeConst.SecondPerDay;
            return startWeekTS;
        }


        /// <summary>
        /// 根据传入的年月日获取对应的服务器时间戳 2020.3.20
        /// 一般用来计算开服时间.
        /// </summary>
        /// <param name="serverTime"></param>
        public static long GetServerTimeFromYMD(int year, int month, int day, int hour = 0)
        {
            DateTime dateTime = new System.DateTime(year, month, day, hour, 0, 0, DateTimeKind.Local);
            return GetServerTimestamp(dateTime);
        }
    }
}
