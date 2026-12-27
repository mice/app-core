using System;
using System.Collections;
using System.Collections.Generic;

/// <summary>
/// 周期刷新规则:
/// 提供的功能:
/// 1. 提供接口查询在特定时间点的状态,未开始,开始,
/// 2. 提供接口查询下一次开始的时间节点.
/// 
/// 测试:
/// 每天0点刷新,8点开始,持续1小时到9点
/// 每天4点刷新,8点开始,持续1小时到9点
/// 每3天0点刷新,8点开始,持续2小时到9点---需要知道活动开始节点,和当前时间
/// 每1周刷新一次,星期2刷新,0点开始,持续7天
/// 每2周刷新一次,星期4刷新,0点开始,持续14天---需要知道活动开始节点,和当前时间
/// 每4周刷新一次,星期6刷新,0点开始,持续28天---需要知道活动开始节点,和当前时间
/// 每1月刷新一次,1日刷新,0点开始,持续3天
/// </summary>
public class ResetPeriodData
{
    public uint ResetType;
    public uint ConfigID;

    /// <summary>
    /// 周期第几次
    /// </summary>
    public uint startInterval { get; private set; }
    /// <summary>
    /// 开始时间节点,为秒
    /// </summary>
    public uint start { get; private set; }= 0;

    /// <summary>
    /// 当为 -1,表示到下一次刷新.
    /// </summary>
    public int duration { get; private set; } = -1;

    /// <summary>
    /// 周期长度,1天,2天,1周,2周
    /// </summary>
    private int interval { get; set; }
    /// <summary>
    /// 每日的刷新
    /// </summary>
    /// <param name="configID"></param>
    /// <param name="start"></param>
    /// <param name="duration"></param>
    /// <returns></returns>
    public static ResetPeriodData CreateDay(uint configID,uint startInSec,int duration,uint interval = 1, uint intervalStart = 0)
    {
        var periodData = new ResetPeriodData();
        periodData.ConfigID = configID;
        periodData.ResetType = (uint)ResetPeriodType.Day;
        interval = interval>1?interval:1;//保证最小是一次;
        periodData.interval = (int)interval;
        periodData.startInterval = intervalStart > 1 ? intervalStart : 0;//周期的第几小时,第几天,
        uint secondPerDay = (uint)TimeSpan.FromDays(1).TotalSeconds;
        if (interval == 1)
        {
            periodData.start = startInSec;
        }
        else
        {
            periodData.start = secondPerDay * intervalStart + startInSec;
        }
       
        if (duration < 0)
        {
            periodData.duration = (int)(secondPerDay * interval - periodData.start);//总时长-开始时间点.
        }
        else
        {
            periodData.duration = duration;
        }
      
        periodData.interval = (int)interval;
        return periodData;
    }

    /// <summary>
    /// 星期为周期的循环.
    /// </summary>
    /// <param name="configID"></param>
    /// <param name="startInSec"></param>
    /// <param name="duration"></param>
    /// <param name="interval"></param>
    /// <param name="startDay">//星期天为0;</param>
    /// <returns></returns>
    public static ResetPeriodData CreateWeek(uint configID,uint startInSec, int duration, uint startDay, uint interval,uint intervalStart = 0)
    {
        var periodData = new ResetPeriodData();
        periodData.ConfigID = configID;
        periodData.ResetType = (uint)ResetPeriodType.Week;
        interval = interval > 1 ? interval : 1;//保证最小是一次;
        periodData.interval = (int)interval;
        periodData.startInterval = startDay;//周期的第几小时,第几天,
        uint secondPerDay = (uint)TimeSpan.FromDays(1).TotalSeconds;
        if (interval == 1)
        {
            periodData.start = startInSec + startDay != 0 ? startDay : 7 * secondPerDay;
        }
        else
        {
            periodData.start = (uint)(intervalStart * secondPerDay * 7 + secondPerDay * startDay + startInSec);
        }

        if (duration < 0)
        {
            periodData.duration = (int)(secondPerDay * 7 * interval - periodData.start);//总时长-开始
        }
        else
        {
            periodData.duration = duration;
        }

        periodData.interval = (int)interval;
        return periodData;
    }

    /// <summary>
    /// 不允许创建
    /// </summary>
    private ResetPeriodData()
    {

    }
  

    /// <summary>
    /// 0表示未开始,1表示进行中,2,表示结束
    /// </summary>
    /// <param name="timeStamp"></param>
    /// <param name="startInterval">如果是多次,需要提供开始的循环的点,比如2周一次的,需要知道现在是两周中的第一周,还是第二周</param>
    /// <returns></returns>
    public uint GetState(long timeStamp,uint beginTS = 0)
    {
        if (this.ResetType == (uint)ResetPeriodType.Day)
        {
            return _GetDayState(timeStamp, beginTS);
        }else if(this.ResetType == (uint)ResetPeriodType.Week)
        {
            return _GetWeekState(timeStamp, beginTS);
        }
        return 0;
    }

    private uint _GetWeekState(long timeStamp, uint beginTS = 0)
    {
        var date = ActivityClock.ServerTimestampToDateTime(timeStamp);
        if (interval == 1)
        {
            var tmpSeconds = date.DayOfWeek;
            //把开始时间和结束时间转化为,这个周的开始时间节点和结束时间节点.
            return _GetState((long)tmpSeconds, start, start + duration);
        }

        return 0;
    }

    private uint _GetDayState(long timeStamp, uint beginTS = 0)
    {
        var date = ActivityClock.ServerTimestampToDateTime(timeStamp);
        //如果是每日
        if (interval == 1)
        {
            var tmpSeconds = date.TimeOfDay.TotalSeconds;
            return _GetState((long)tmpSeconds, start, start + duration);
        }
      
        //计算开始的天,
        //计算结束的天;
        //计算天是这个循环的第几天;
        var startDay = DayCircleCalc.GetHourOfDayTS(beginTS);//开始的日期;
        var totalDays = (int)Math.Floor((float)((timeStamp - startDay) / TimeSpan.FromDays(1).TotalSeconds));
        
        var intervalStartDay = (long)(startDay + TimeSpan.FromDays((totalDays/interval) * interval).TotalSeconds);

        long spanStart = start + intervalStartDay;
        long spanEnd = duration + spanStart;
        
        return _GetState(timeStamp, spanStart, spanEnd);
    }

    private uint _GetState(long timeStamp, long spanStart, long spanEnd)
    {
        return timeStamp < spanStart 
            ? 0u:
            timeStamp > spanEnd 
            ? 2u:
            1u;
    }


    public long GetNextResetTimeStamp(long timestamp)
    {
        return 0;
    }
}

public class ResetPeriodManager
{
    private Dictionary<uint, ResetPeriodData> resetPeriodDict = new Dictionary<uint, ResetPeriodData>();

    public void AddData(ResetPeriodData data)
    {
        if (resetPeriodDict.TryGetValue(data.ConfigID, out var _config))
        {
            if (_config != data)
            {
                //TODO----not good;
            }
        }
        resetPeriodDict[data.ConfigID] = data;
    }

    /// <summary>
    /// 当前的这个配置的状态;
    /// </summary>
    /// <param name="configID"></param>
    /// <param name="timestamp"></param>
    /// <returns></returns>
    public uint GetState(uint configID,long timestamp,uint startInterval = 0)
    {
        if(resetPeriodDict.TryGetValue(configID,out var _config))
        {
            return _config.GetState(timestamp, startInterval);
        }
        return 0;
    }

    /// <summary>
    /// 下次刷新的时间节点.
    /// </summary>
    /// <param name="configID"></param>
    /// <param name="timestamp"></param>
    /// <returns></returns>
    public long GetNextResetTimeStamp(uint configID, long timestamp)
    {
        if (resetPeriodDict.TryGetValue(configID, out var _config))
        {
            return _config.GetNextResetTimeStamp(timestamp);
        }
        return 0;
    }
}
