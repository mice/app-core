using System.Collections;
using System.Collections.Generic;

public class ActivityGroup
{
    private Dictionary<uint, ActivityInfo> activityDict = new Dictionary<uint, ActivityInfo>();
    private Dictionary<uint, uint> activityStateDict = new Dictionary<uint, uint>();
    /// <summary>
    /// 最近一个可以开放的
    /// </summary>
    public long nearest_open_timeStamp { get; private set; } = 0;
    /// <summary>
    /// 最近一个会结束的.
    /// </summary>
    public long nearest_close_timeStamp { get; private set; } = long.MaxValue;
    public uint Group { get; private set; }

    /// <summary>
    /// 是否有需要开始的活动
    /// </summary>
    /// <returns></returns>
    public bool HasNearestOpen() => nearest_open_timeStamp > 0;

    /// <summary>
    /// 是否有需要结束的活动.
    /// </summary>
    /// <returns></returns>
    public bool HasNearestClose() => nearest_close_timeStamp != long.MaxValue;

    public ActivityGroup(uint group)
    {
        // Group zero holds activities without a group mask.
        this.Group = group;
        ResetTimeStamp();
    }

    public bool IsEmpty() => activityDict.Count == 0;

    public void AddActivity(ActivityInfo activity)
    {
        var activity_id = activity.id;
        var tempState = activity.GetState(ActivityClock.ServerTimestamp);
        activityDict[activity_id] = activity;
        UpdateActivityState(activity_id, tempState, activity);
    }
  
    public void RemoveActivity(ActivityInfo activity)
    {
        if (activityDict.ContainsKey(activity.id))
        {
            var serverTimestamp = ActivityClock.ServerTimestamp;
            activityDict.Remove(activity.id);
            activityStateDict.Remove(activity.id);

            UpdateAllActivity(serverTimestamp);
        }
    }

    private void UpdateActivityState(uint activity_id,uint tempState, ActivityInfo activity)
    {
        activityStateDict[activity_id] = tempState;

        if (tempState == 0)
        {
            if (this.nearest_open_timeStamp == 0 || this.nearest_open_timeStamp > activity.beginTS)
            {
                this.nearest_open_timeStamp = activity.beginTS;
            }
        }
        else if (tempState == 1)
        {
            if (this.nearest_close_timeStamp > activity.endTS)
            {
                this.nearest_close_timeStamp = activity.endTS;
            }
        }
    }

    private void ResetTimeStamp()
    {
        nearest_open_timeStamp = 0;
        nearest_close_timeStamp = long.MaxValue;
    }

    public void UpdateAllActivity()
    {
        UpdateAllActivity(ActivityClock.ServerTimestamp);
    }

    private void UpdateAllActivity(long serverTimestamp)
    {
        ResetTimeStamp();
        foreach (var activity in activityDict.Values)
        {
            var tempState = activity.GetState(serverTimestamp);
            UpdateActivityState(activity.id, tempState, activity);
        }
    }
}
