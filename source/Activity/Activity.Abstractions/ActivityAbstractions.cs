public static class TimeConst
{
    /// <summary>
    /// 1分钟的秒数
    /// </summary>
    public const uint SecondPerMinute = 60;

    /// <summary>
    /// 1小时的秒数
    /// </summary>
    public const uint SecondPerHour = 60 * 60;

    /// <summary>
    /// 1天的秒数
    /// </summary>
    public const uint SecondPerDay = 60 * 60 * 24;

    /// <summary>
    /// 1周的秒数
    /// </summary>
    public const uint SecondPerWeek = 60 * 60 * 24 * 7;
}

public enum CircleResetType
{
    None = 4,
    Day = 0,
    Week = 1,
    Month = 2,
    Hour = 3,
}

public enum ResetPeriodType
{
    None = 4,
    Day = 0,
    Week = 1,
    Month = 2,
    Hour = 3,
}

public readonly struct ActivityTimeRange
{
    public static ActivityTimeRange None { get; } = new ActivityTimeRange(-1, -1);

    public long begin { get; }
    public long end { get; }

    public ActivityTimeRange(long begin, long end)
    {
        this.begin = begin;
        this.end = end;
    }

    public void Deconstruct(out long begin, out long end)
    {
        begin = this.begin;
        end = this.end;
    }
}

public interface ICircleCalc
{
    /// <summary>
    /// 获取timeStamp时间节点的状态.
    /// 如果是单次循环, beginTS可以不需要.
    /// 如果是多次循环, beginTS需要用来计算当前时段的开始节点.
    /// </summary>
    uint GetState(long timeStamp, long beginTS, out ActivityTimeRange begin2End);

    /// <summary>
    /// 计算下一次开始的时间节点.
    /// </summary>
    long GetNextResetTS(long timestamp, long beginTS);

    /// <summary>
    /// 当前如果在进行中, 返回开始和结束; 否则返回(-1,-1).
    /// </summary>
    (long, long) GetBegin2End(long timestamp, long beginTS);
}

public struct StateResult
{
    public uint state;
    public long beginTS;
    public long endTS;
}
