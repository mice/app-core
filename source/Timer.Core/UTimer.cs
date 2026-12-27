using System;

/// <summary>
/// 在主线程初始化和替换实例。默认实现支持后台提交任务，回调在驱动线程执行。
/// 注册成功返回非零 ID，未绑定或注册失败时返回 0。
/// 默认不缓存、不同步执行回调，也不会自行创建驱动，避免改变宿主的执行时序。
/// </summary>
public static class UTimer
{
    private static volatile Timer.ITimer current;
    private static volatile int ownerThread;

    // Unity 兼容组件仅在入口未绑定时安装驱动，销毁时也只能解除自己创建的绑定。
    internal static bool IsCurrent(Timer.ITimer timer) => ReferenceEquals(current, timer);

    // 自定义 ITimer 没有驱动队列契约，只允许安装它的线程直接调用。
    private static Timer.ITimer Current
    {
        get
        {
            var timer = current;
            return timer is Timer.TimerImpl || IsOwner ? timer : null;
        }
    }

    private static bool IsOwner => ownerThread == Environment.CurrentManagedThreadId;

#if UTIMER_DIAGNOSTICS
    /// <summary>默认调度器的实例诊断。未绑定或使用其他实现时为 null，发布构建不包含此属性。</summary>
    public static Timer.TimerDiagnostics Diagnostics => (current as Timer.TimerImpl)?.Diagnostics;
#endif

    /// <summary>安装默认调度器。传入空驱动时保留原绑定和待执行任务。</summary>
    public static void Init(Timer.ITimerDriver driver)
    {
        if (driver != null && (current == null || IsOwner))
            SetTimer(new Timer.TimerImpl(driver));
    }

    /// <summary>
    /// 替换并释放原计时器，驱动由宿主管理。传入 null 解除绑定，重复安装同一实例无操作。
    /// </summary>
    public static void SetTimer(Timer.ITimer impl)
    {
        if (ReferenceEquals(current, impl) || (current != null && !IsOwner) ||
            (impl is Timer.TimerImpl timer && !timer.IsOwner))
            return;

        var previous = current;
        ownerThread = impl == null ? 0 : Environment.CurrentManagedThreadId;
        current = impl;
        // 第三方实现清理失败时仍需尝试释放，不能让异常打断新的绑定。
        try { previous?.Clear(); }
        catch (Exception) { /* 第三方实现失败时仍允许解绑和后续调度。 */ }
        try { (previous as IDisposable)?.Dispose(); }
        catch (Exception) { /* 第三方实现失败时仍允许解绑和后续调度。 */ }
    }

    /// <summary>零秒等待下一帧。负数或非有限延迟返回 0。</summary>
    public static uint SetTimeOut(Action action, float second)
    {
        if (action == null || !Timer.TimerValidation.IsValidDelta(second))
            return 0;

        try { return Current?.SetTimeOut(action, second) ?? 0; }
        catch (Exception) { return 0; }
    }

    /// <summary>周期必须为有限正数。无效时返回 0，不登记任务。</summary>
    public static uint SetInterval(Action action, float intervalInSec)
    {
        if (action == null || !(intervalInSec > 0) || float.IsInfinity(intervalInSec))
            return 0;

        try { return Current?.SetInterval(action, intervalInSec) ?? 0; }
        catch (Exception) { return 0; }
    }

    /// <summary>等待驱动的下一帧开始。驱动缺失时不以固定延迟模拟帧。</summary>
    public static uint NextFrame(Action action)
    {
        if (action == null)
            return 0;

        try { return Current?.NextFrame(action) ?? 0; }
        catch (Exception) { return 0; }
    }

    /// <summary>等待下一个帧末信号。未绑定或回调为空时返回 0。</summary>
    public static uint EndOfFrame(Action action)
    {
        if (action == null)
            return 0;

        try { return Current?.EndOfFrame(action) ?? 0; }
        catch (Exception) { return 0; }
    }

    /// <summary>取消任务。无论 ID 是否存在均可用返回值 0 重置原 ID。</summary>
    public static uint ClearTimer(uint timeID)
    {
        try { Current?.ClearTimer(timeID); }
        catch (Exception) { /* 第三方实现失败时仍允许解绑和后续调度。 */ }
        return 0;
    }

    /// <summary>清空任务，保留驱动。未绑定时无操作。</summary>
    public static void Clear()
    {
        try { Current?.Clear(); }
        catch (Exception) { /* 第三方实现失败时仍允许解绑和后续调度。 */ }
    }
}
