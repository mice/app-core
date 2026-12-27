using System;
using Timer;
using UnityEngine;

/// <summary>旧版计时器入口。任务和 ID 与 UTimer 共享，已有宿主绑定优先。</summary>
public class JobScheduler : MonoBehaviourSingleton<JobScheduler>, global::ITimer
{
    public static JobScheduler Instance => I;

    /// <summary>异步投递到 Unity 主线程，无需创建 JobScheduler 或安装计时器。</summary>
    public static void QueueOnMainThread(Action action)
    {
        if (action == null) throw new ArgumentNullException(nameof(action));
        UnitySynchronizationContextUtility.UnitySynchronizationContext.Post(state => ((Action)state)(), action);
    }

    /// <summary>异步投递到 Unity 主线程，原样传递参数。</summary>
    public static void QueueOnMainThread(Action<object> action, object param)
    {
        if (action == null) throw new ArgumentNullException(nameof(action));
        UnitySynchronizationContextUtility.UnitySynchronizationContext.Post(action.Invoke, param);
    }

    /// <summary>正延迟从主线程收到请求时开始计时，使用当时绑定的 UTimer。</summary>
    public static void QueueOnMainThread(Action<object> action, object param, float delay)
    {
        if (delay == 0f)
        {
            QueueOnMainThread(action, param);
            return;
        }
        if (action == null) throw new ArgumentNullException(nameof(action));
        if (!(delay > 0f) || float.IsInfinity(delay)) throw new ArgumentOutOfRangeException(nameof(delay));

        QueueOnMainThread(() =>
        {
            if (UTimer.SetTimeOut(() => action(param), delay) == 0)
                Debug.LogError("JobScheduler.QueueOnMainThread could not register the delayed callback with UTimer.");
        });
    }

    private TimerImpl ownedTimer;
    private UnityTimerDriver ownedDriver;

    protected override void OnAwake()
    {
        if (!Application.isPlaying || this != I)
            return;

        AppStatus.realtimeSinceStartup = Time.realtimeSinceStartup;
        if (!UTimer.IsCurrent(null))
            return;

        var driver = GetComponent<UnityTimerDriver>();
        if (driver == null)
            driver = ownedDriver = gameObject.AddComponent<UnityTimerDriver>();
        if (!driver.isActiveAndEnabled)
            return;

        ownedTimer = new TimerImpl(driver, Debug.LogException);
        UTimer.SetTimer(ownedTimer);
    }

    private void OnEnable()
    {
        if (ownedDriver != null && ownedTimer != null && UTimer.IsCurrent(ownedTimer))
            ownedDriver.enabled = true;
    }

    protected override void OnDisable()
    {
        if (ownedDriver != null && ownedTimer != null && UTimer.IsCurrent(ownedTimer))
            ownedDriver.enabled = false;
        base.OnDisable();
    }

    protected override void OnDestroySingleton()
    {
        if (ownedTimer != null && UTimer.IsCurrent(ownedTimer))
            UTimer.SetTimer(null);
        if (ownedDriver != null)
            Destroy(ownedDriver);
    }

    // TimeUtils 依赖此快照。帧事件和计时只由 UTimer 的驱动推进。
    private void Update() => AppStatus.realtimeSinceStartup = Time.realtimeSinceStartup;

    public uint SetTimeOut(Action action, float second) => UTimer.SetTimeOut(action, second);
    public uint SetInterval(Action action, float intervalInSec) => UTimer.SetInterval(action, intervalInSec);
    public uint NextFrame(Action action) => UTimer.NextFrame(action);
    public uint EndOfFrame(Action callback) => UTimer.EndOfFrame(callback);
    public uint ClearTimer(uint timeID) => UTimer.ClearTimer(timeID);

    // 旧版公开任务均不使用此倍率。保留读写兼容性，实际时间增量由宿主驱动决定。
    public float TimeScale { get; private set; } = 1f;
    public void SetTimeScale(float timeScale) => TimeScale = timeScale;
}
