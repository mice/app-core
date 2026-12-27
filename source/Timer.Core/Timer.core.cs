using System;

namespace Timer
{
    /// <summary>
    /// 时间提供者接口，用于获取时间相关信息。
    /// 实现类应提供 Unity Time 相关的时间值，便于测试时注入模拟时间。
    /// </summary>
    public interface ITimeProvider
    {
        /// <summary>受 Time.timeScale 影响的时间（对应 Time.time）</summary>
        float Time { get; }
        
        /// <summary>不受 Time.timeScale 影响的时间（对应 Time.unscaledTime）</summary>
        float UnscaledTime { get; }
        
        /// <summary>实时启动时间（对应 Time.realtimeSinceStartup）</summary>
        float RealtimeSinceStartup { get; }
        
        /// <summary>当前帧数（对应 Time.frameCount）</summary>
        int FrameCount { get; }
    }

    /// <summary>
    /// 计时器句柄。
    /// 计时器为不可变数据：创建后时间参数不可改变，不支持 Restart 或中途修改时间。
    /// 只能进行状态控制：暂停、恢复、取消。
    /// </summary>
    public interface ITimerHandle
    {
        /// <summary>计时器唯一标识符</summary>
        uint Id { get; }
        
        /// <summary>计时器是否有效（未取消且未完成）</summary>
        bool IsValid { get; }
        
        /// <summary>计时器当前状态</summary>
        TimerState State { get; }

        /// <summary>已过去的时间（秒）</summary>
        float Elapsed { get; }

        /// <summary>
        /// 暂停计时器。
        /// 只能在 Running 状态下调用，调用后状态变为 Paused。
        /// </summary>
        /// <exception cref="InvalidOperationException">当状态不是 Running 时抛出</exception>
        void Pause();
        
        /// <summary>
        /// 恢复计时器。
        /// 只能在 Paused 状态下调用，调用后状态变为 Running。
        /// </summary>
        /// <exception cref="InvalidOperationException">当状态不是 Paused 时抛出</exception>
        void Resume();
        
        /// <summary>
        /// 取消计时器。
        /// 可以在任何状态下调用，调用后状态变为 Cancelled，计时器将不再执行。
        /// </summary>
        void Cancel();

        /// <summary>
        /// 重新绑定 owner。
        /// 对象销毁后自动清理计时器，避免内存泄漏。
        /// </summary>
        void RebindOwner(object owner);
    }

    /// <summary>
    /// 游戏计时器接口。
    /// 实现类应通过构造函数或工厂方法接收 ITimeProvider，用于时间计算。
    /// 测试时可注入模拟的 ITimeProvider 以控制时间流逝。
    /// </summary>
    public interface IGameTimer
    {
        /// <summary>
        /// 创建一个一次性延迟计时器（类似 JavaScript 的 setTimeout）。
        /// 计时器创建后时间参数不可改变，如需重新计时请创建新的计时器。
        /// </summary>
        /// <param name="seconds">
        /// 延迟时间（秒）。
        /// - 为 0 表示下一帧执行（类似 setTimeout(fn, 0)），但受 TimerMode 影响
        /// - 必须 >= 0，否则抛出 ArgumentException
        /// </param>
        /// <param name="callback">延迟结束后执行的回调</param>
        /// <param name="mode">时间模式，默认为 Scaled。当 seconds = 0 时，仍受此模式影响</param>
        /// <param name="owner">拥有者对象，销毁后自动清理计时器</param>
        /// <returns>计时器句柄</returns>
        /// <exception cref="ArgumentException">当 seconds < 0 时抛出</exception>
        /// <exception cref="ArgumentNullException">当 callback 为 null 时抛出</exception>
        ITimerHandle Delay(
            float seconds,
            Action callback,
            TimerMode mode = TimerMode.Scaled,
            object owner = null);

        /// <summary>
        /// 创建一个周期性 Interval 计时器（类似 JavaScript 的 setInterval）。
        /// 计时器创建后时间参数不可改变，如需修改间隔请创建新的计时器。
        /// </summary>
        /// <param name="interval">执行间隔（秒），必须 > 0</param>
        /// <param name="callback">每次间隔到达时执行的回调</param>
        /// <param name="mode">时间模式，默认为 Scaled</param>
        /// <param name="owner">拥有者对象，销毁后自动清理计时器</param>
        /// <returns>计时器句柄</returns>
        /// <exception cref="ArgumentException">当 interval <= 0 时抛出</exception>
        /// <exception cref="ArgumentNullException">当 callback 为 null 时抛出</exception>
        ITimerHandle Interval(
            float interval,
            Action callback,
            TimerMode mode = TimerMode.Scaled,
            object owner = null);

        /// <summary>
        /// 创建一个下一帧执行的计时器。
        /// 基于 Unity 的帧执行机制，通过 Time.frameCount 判断是否到达目标帧。
        /// 不依赖时间模式（TimerMode），始终绑定 Unity 执行帧。
        /// 与 Delay(0) 的区别：NextFrame 始终基于帧计数，不受 TimerMode 影响，更适合 Unity 的思考方式。
        /// </summary>
        /// <param name="callback">下一帧执行的回调</param>
        /// <param name="owner">拥有者对象，销毁后自动清理计时器</param>
        /// <returns>计时器句柄</returns>
        /// <exception cref="ArgumentNullException">当 callback 为 null 时抛出</exception>
        ITimerHandle NextFrame(
            Action callback,
            object owner = null);

        // ------------------------------
        // Global Control
        // ------------------------------

        /// <summary>
        /// 暂停所有计时器。
        /// 将所有 Running 状态的计时器变为 Paused 状态。
        /// </summary>
        void PauseAll();
        
        /// <summary>
        /// 恢复所有计时器。
        /// 将所有 Paused 状态的计时器变为 Running 状态。
        /// </summary>
        void ResumeAll();
        
        /// <summary>
        /// 取消所有计时器。
        /// 将所有计时器的状态变为 Cancelled，并清理所有计时器。
        /// </summary>
        void CancelAll();
    }

    /// <summary>计时器时间模式</summary>
    public enum TimerMode
    {
        /// <summary>
        /// 受 Time.timeScale 影响，游戏暂停时（timeScale = 0）计时器也会暂停。
        /// 适用于游戏逻辑、技能冷却、战斗计时等。
        /// </summary>
        Scaled,
        
        /// <summary>
        /// 不受 Time.timeScale 影响，但受游戏循环影响。
        /// 游戏暂停时（timeScale = 0）计时器继续运行，但应用切到后台时（Update 不执行）时间会停止。
        /// 适用于 UI 动画、暂停菜单、提示倒计时等。
        /// </summary>
        Unscaled,
        
        /// <summary>
        /// 使用 Time.realtimeSinceStartup，完全独立于游戏时间和游戏循环。
        /// 即使游戏暂停或应用切到后台，时间仍继续增长（基于系统真实时间）。
        /// 适用于网络超时、真实世界时间相关功能、需要精确计时的场景。
        /// </summary>
        Realtime,
    }

    /// <summary>计时器状态</summary>
    public enum TimerState
    {
        /// <summary>运行中</summary>
        Running,
        
        /// <summary>已暂停</summary>
        Paused,
        
        /// <summary>已完成（Delay 执行完毕或 Interval 被取消）</summary>
        Finished,
        
        /// <summary>已取消</summary>
        Cancelled,
    }
}