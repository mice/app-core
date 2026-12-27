using System;

/// <summary>为活动分组和周期规则提供宿主的服务器时钟。</summary>
public static class ActivityClock
{
    private static volatile Callbacks callbacks;

    /// <summary>在使用活动分组或周期规则前，绑定服务器时间及其日历换算。</summary>
    /// <param name="getServerTimestamp">返回当前服务器时间戳，单位为秒。</param>
    /// <param name="serverTimestampToDateTime">将同一时间基准的时间戳换算为服务器时区的日期和时间。</param>
    public static void Init(Func<long> getServerTimestamp, Func<long, DateTime> serverTimestampToDateTime)
    {
        callbacks = new Callbacks(
            getServerTimestamp ?? throw new ArgumentNullException(nameof(getServerTimestamp)),
            serverTimestampToDateTime ?? throw new ArgumentNullException(nameof(serverTimestampToDateTime)));
    }

    internal static long ServerTimestamp => Current.GetServerTimestamp();

    internal static DateTime ServerTimestampToDateTime(long timestamp) => Current.ServerTimestampToDateTime(timestamp);

    private static Callbacks Current => callbacks ?? throw new InvalidOperationException(
        "Call ActivityClock.Init before using the activity clock.");

    private sealed class Callbacks
    {
        public readonly Func<long> GetServerTimestamp;
        public readonly Func<long, DateTime> ServerTimestampToDateTime;

        public Callbacks(Func<long> getServerTimestamp, Func<long, DateTime> serverTimestampToDateTime)
        {
            GetServerTimestamp = getServerTimestamp;
            ServerTimestampToDateTime = serverTimestampToDateTime;
        }
    }
}
