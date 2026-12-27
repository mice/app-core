using System.Collections;
using System.Collections.Generic;

public class ActivityManager
{
    public Dictionary<uint, ActivityInfo> activityDict = new Dictionary<uint, ActivityInfo>();

    private ActivityGroup[] groupDict = new ActivityGroup[3];

    private System.Collections.Generic.List<ActivityGroup> updateList = new System.Collections.Generic.List<ActivityGroup>();
    private uint[] ActivityTypes = new uint[]
    {
        0x0,
        0x01,
        0x02
    };

    public ActivityManager()
    {
        Init();
    }

    private void Init()
    {
        for (int i = 0; i < ActivityTypes.Length; i++)
        {
            groupDict[i] = new ActivityGroup(ActivityTypes[i]);
        }
    }

    public void AddActivity(ActivityInfo activity)
    {
        if(activityDict.TryGetValue(activity.id,out var old_activity))
        {
            if (activity != old_activity)
            {
                throw new System.Exception("Not The Same");
            }
        }
        else
        {
            activityDict[activity.id] = activity;

            if (activity.groupID == 0)
            {
                groupDict[0].AddActivity(activity);
            }
            else
            {
                for (int i = 1; i < ActivityTypes.Length; i++)
                {
                    if((activity.groupID & ActivityTypes[i]) > 0)
                    {
                        groupDict[i].AddActivity(activity);
                    }
                }
            }
        }
    }

    public void RemoveActivity(ActivityInfo activity)
    {
        RemoveActivityBy(activity.id);
    }

    public void RemoveActivityBy(uint activity_id)
    {
        if (activityDict.TryGetValue(activity_id, out var activity))
        {
            activityDict.Remove(activity_id);

            if (activity.groupID == 0)
            {
                groupDict[0].RemoveActivity(activity);
            }
            else
            {
                for (int i = 1; i < ActivityTypes.Length; i++)
                {
                    if ((activity.groupID & ActivityTypes[i]) > 0)
                    {
                        groupDict[i].RemoveActivity(activity);
                    }
                }
            }
        }
    }
}
