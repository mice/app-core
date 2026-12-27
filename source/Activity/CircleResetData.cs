using System.Collections;
using System.Collections.Generic;


public class CircleResetData
{
    private Dictionary<uint, CircleResetInfo> resetPeriodDict = new Dictionary<uint, CircleResetInfo>();

    public void AddData(CircleResetInfo data)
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

    public CircleResetInfo GetBy(uint configID)
    {
        resetPeriodDict.TryGetValue(configID, out var _info);
        return _info;
    }

    /// <summary>
    /// 当前的这个配置的状态; 0表示未开始,1表示进行中,2,表示结束
    /// </summary>
    /// <param name="configID"></param>
    /// <param name="timestamp"></param>
    /// <returns></returns>
    public uint GetState(uint configID, long timestamp, uint startTS = 0)
    {
        if (resetPeriodDict.TryGetValue(configID, out var _config))
        {
            return _config.GetState(timestamp, startTS);
        }
        return 0;
    }

    /// <summary>
    /// 当前的这个配置的状态; 0表示未开始,1表示进行中,2,表示结束
    /// </summary>
    /// <param name="configID"></param>
    /// <param name="timestamp"></param>
    /// <returns></returns>
    public uint GetState(uint configID, long timestamp, uint startTS, out ActivityTimeRange begin2End)
    {
        if (resetPeriodDict.TryGetValue(configID, out var _config))
        {
            return _config.GetState(timestamp, startTS, out begin2End);
        }
        begin2End = ActivityTimeRange.None;
        return 0;
    }

    /// <summary>
    /// 下次刷新的时间节点.
    /// </summary>
    /// <param name="configID"></param>
    /// <param name="timestamp"></param>
    /// <returns></returns>
    public long GetNextResetTimeStamp(uint configID, long timestamp, uint startTS = 0)
    {
        if (resetPeriodDict.TryGetValue(configID, out var _config))
        {
            return _config.GetNextResetTS(timestamp, startTS);
        }
        return 0;
    }

    /// <summary>
    /// 计算当前如果在进行中,返回开始,结束;
    /// 否则返回(-1,-1);
    /// </summary>
    /// <param name="configID"></param>
    /// <param name="timestamp"></param>
    /// <param name="startTS"></param>
    /// <returns></returns>
    public (long, long) GetBegin2End(uint configID, long timestamp, uint startTS = 0)
    {
        if (resetPeriodDict.TryGetValue(configID, out var _config))
        {
            return _config.GetBegin2End(timestamp, startTS);
        }
        return (-1,-1);
    }
}
