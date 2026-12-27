using System;

/// <summary>
/// 周期刷新规则:
/// 提供的功能:
/// 1. 提供接口查询在特定时间点的状态,未开始,开始,
/// 2. 提供接口查询下一次开始的时间节点.
/// </summary>
public class CircleResetInfo
{
    public uint ResetType;
    public uint ConfigID;

    /// <summary>
    /// 周期内从 0 开始的小时、天或周偏移。
    /// </summary>
    public uint startInterval { get; private set; }
    /// <summary>
    /// 开始时间节点,为秒
    /// </summary>
    public uint start { get; private set; }= 0;

    /// <summary>
    /// 持续秒数。按月循环时，非正值表示持续到下一次开启。
    /// </summary>
    public int duration { get; private set; } = -1;

    /// <summary>
    /// 周期长度,1天,2天,1周,2周
    /// </summary>
    public int interval { get;private set; }
    //用于计算状态和下次更新.
    private ICircleCalc calc;

    /// <summary>
    /// 每隔 interval 天刷新，intervalStart 为周期内从 0 开始的天数偏移。
    /// </summary>
    public static CircleResetInfo CreateDay(uint configID, uint startInSec, int duration, uint interval = 1, uint intervalStart = 0)
    {
        var rule = CreateFixed(configID, CircleResetType.Day, TimeConst.SecondPerDay,
            startInSec, duration, interval, intervalStart);
        rule.calc = new DayCircleCalc(rule);
        return rule;
    }

    /// <summary>
    /// 周一为一周的起点。startDay 为 0 时表示周日，intervalStart 是周期内的周偏移。
    /// </summary>
    public static CircleResetInfo CreateWeek(uint configID, uint startInSec, int duration, uint startDay, uint interval, uint intervalStart = 0)
    {
        uint dayIndex = startDay == 0 ? 6 : startDay - 1;
        var rule = CreateFixed(configID, CircleResetType.Week, TimeConst.SecondPerWeek,
            dayIndex * TimeConst.SecondPerDay + startInSec, duration, interval, intervalStart);
        rule.calc = new WeekCircleCalc(rule);
        return rule;
    }

    /// <summary>每隔 interval 小时刷新，intervalStart 是周期内的小时偏移。</summary>
    public static CircleResetInfo CreateHour(uint configID, uint startInSec, int duration, uint interval, uint intervalStart = 0)
    {
        var rule = CreateFixed(configID, CircleResetType.Hour, TimeConst.SecondPerHour,
            startInSec, duration, interval, intervalStart);
        if (rule.start >= (long)rule.interval * TimeConst.SecondPerHour)
            Console.Error.WriteLine($"Activity {configID}: hourly reset start {rule.start} exceeds the cycle bounds.");

        rule.calc = new HourCircleCalc(rule);
        return rule;
    }

    private static CircleResetInfo CreateFixed(uint configID, CircleResetType type, uint unit,
        uint startInSec, int duration, uint interval, uint intervalStart)
    {
        interval = Math.Max(1u, interval);
        uint offset = intervalStart * unit + startInSec;
        return new CircleResetInfo
        {
            ConfigID = configID,
            ResetType = (uint)type,
            interval = (int)interval,
            startInterval = intervalStart,
            start = offset,
            duration = duration > 0 ? duration : (int)(interval * unit - offset)
        };
    }

    /// <summary>每月按 1 至 31 日配置，短月取最后一天。非正时长持续到下一次开启。</summary>
    public static CircleResetInfo CreateMonth(uint configID, uint startInSec, int duration, uint dayOfMonth)
    {
        if (dayOfMonth < 1 || dayOfMonth > 31)
            throw new ArgumentOutOfRangeException(nameof(dayOfMonth));

        var rule = new CircleResetInfo
        {
            ConfigID = configID,
            ResetType = (uint)CircleResetType.Month,
            interval = 1,
            start = (dayOfMonth - 1) * TimeConst.SecondPerDay + startInSec,
            duration = duration
        };
        rule.calc = new MonthCirclCalc(rule);
        return rule;
    }

    /// <summary>
    /// 只有开始和结束的.
    /// </summary>
    /// <param name="configID"></param>
    /// <param name="startInSec"></param>
    /// <param name="duration"></param>
    /// <returns></returns>
    public static CircleResetInfo CreateNoneReset(uint configID,uint startInSec,int duration)
    {
        var periodData = new CircleResetInfo();
        periodData.ConfigID = configID;
        periodData.ResetType = (uint)CircleResetType.None;
        periodData.interval = 0;//只能一月一次.
        periodData.startInterval = 0;

        periodData.start = startInSec ;
        //只能即时计算,不能预先计算
        periodData.duration = duration;

        periodData.calc = new NoneCircleCalc(periodData);
        return periodData;
    }

    /// <summary>
    /// 不允许创建
    /// </summary>
    private CircleResetInfo()
    {

    }
    
    public (long, long) GetBegin2End(long currentTS, long beginTS)
    {
        if (this.calc != null)
        {
            return calc.GetBegin2End(currentTS, beginTS);
        }
        return (-1, -1);
    }

    /// <summary>
    /// DayCircleCalc
    /// WeekCircleCalc
    /// </summary>
    /// <param name="currentTS"></param>
    /// <param name="beginTS"></param>
    /// <returns></returns>
    public long GetNextResetTS(long currentTS,long beginTS)
    {
        if (this.calc != null)
        {
            return calc.GetNextResetTS(currentTS, beginTS);
        }
        return currentTS;
    }

    /// <summary>
    /// 0表示未开始,1表示进行中,2,表示结束
    /// </summary>
    /// <param name="currentTS"></param>
    /// <param name="startInterval">如果是多次,需要提供开始的循环的点,比如2周一次的,需要知道现在是两周中的第一周,还是第二周</param>
    /// <returns></returns>
    public uint GetState(long currentTS,uint beginTS = 0)
    {
        if (calc != null)
        {
            return calc.GetState(currentTS, beginTS, out _);
        }
        return 0;
    }

    /// <summary>
    /// 0表示未开始,1表示进行中,2,表示结束
    /// </summary>
    /// <param name="currentTS"></param>
    /// <param name="startInterval">如果是多次,需要提供开始的循环的点,比如2周一次的,需要知道现在是两周中的第一周,还是第二周</param>
    /// <returns></returns>
    public uint GetState(long currentTS, uint beginTS, out ActivityTimeRange begin2End)
    {
        if (calc != null)
        {
            return calc.GetState(currentTS, beginTS, out begin2End);
        }
        begin2End = ActivityTimeRange.None;
        return 0;
    }
}
