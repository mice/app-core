using System.Collections;
using System.Collections.Generic;

/// <summary>
/// 活动相关信息;
/// 后续需要添加;
/// </summary>
public class ActivityInfo
{
    /// <summary>
    /// 组合ID可以是符合的,比如0x01|0x02那么就是主城和大世界都显示的.
    /// </summary>
    public uint groupID { get; private set; }
    /// <summary>
    /// 当前制作还没有统一到一个ID,客户端可以先统一处理..
    /// </summary>
    public uint id { get; private set; }
    /// <summary>
    /// 活动背景图片
    /// </summary>
    public string bg;
    /// <summary>
    /// 活动开始时间节点
    /// </summary>
    public long beginTS { get; private set; }
    /// <summary>
    /// 活动结束时间节点
    /// </summary>
    public long endTS { get; private set; }
    /// <summary>
    /// 点击回调
    /// </summary>
    public System.Action callBack;

    public ActivityInfo(uint id,uint groupID)
    {
        this.id = id;
        this.groupID = groupID;
    }

    public ActivityInfo SetTimeSpan(uint start, uint end)
    {
        if (start > end)
        {
            throw new System.Exception("check start end");
        }
        this.beginTS = start;
        this.endTS = end;
        return this;
    }

    public bool IsInActivity(long currentTS)
    {
        return GetState(currentTS) == 1u;
    }

    /// <summary>
    /// 状态:0为未开始,1为进行中,2为结束
    /// </summary>
    /// <param name="currentTS"></param>
    /// <returns></returns>
    public uint GetState(long currentTS) => CircleResetExt._GetState(currentTS, beginTS, endTS);
}
