using System;

namespace Timer
{
    /// <summary>
    /// 成功返回当前实例内有效的非零 ID。默认实现支持跨线程提交，在驱动线程处理。
    /// 回调为空、参数无效或实例不可用时返回 0，不登记任务，也不要求调用方捕获异常。
    /// </summary>
    public interface ITimer
    {
        /// <summary>延迟秒数必须有限且非负。0 表示下一帧，注册期间不会同步执行回调。</summary>
        uint SetTimeOut(Action action, float second);

        /// <summary>周期必须有限且大于 0。每次时间推进最多执行一次，跳过错过的周期并保留原有相位。</summary>
        uint SetInterval(Action action, float intervalInSec);

        /// <summary>等待下一个帧开始信号。单独推进时间不会触发该任务。</summary>
        uint NextFrame(Action action);

        /// <summary>等待下一个帧末信号。帧末回调中再次登记的任务延至下一帧末。</summary>
        uint EndOfFrame(Action action);

        /// <summary>取消任意类型的任务。未知或已取消的 ID 也安全返回 0。</summary>
        uint ClearTimer(uint timeID);

        /// <summary>清空任务并保留驱动订阅。</summary>
        void Clear();
    }

    /// <summary>时间、帧开始和帧末相互独立。时间增量以秒为单位，同一实例忽略递归推进。</summary>
    public interface ITimerDriver
    {
        event Action<double> OnTick;
        event Action OnFrame;
        event Action OnEndOfFrame;
    }

    internal static class TimerValidation
    {
        // NaN 与 0 比较也会返回 false。
        internal static bool IsValidDelta(double seconds) => seconds >= 0 && !double.IsInfinity(seconds);
    }
}
