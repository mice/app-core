using System;
using System.Diagnostics;

namespace Timer
{
    public sealed partial class TimerImpl
    {
        // Conditional 从调用处移除参数求值。诊断字段及实现也仅在开发构建中编译。
        [Conditional("UTIMER_DIAGNOSTICS")]
        partial void TrackRegistration(ref Entry entry);

        [Conditional("UTIMER_DIAGNOSTICS")]
        partial void TrackPending();

        [Conditional("UTIMER_DIAGNOSTICS")]
        partial void StartMeasurement();

        [Conditional("UTIMER_DIAGNOSTICS")]
        partial void TrackCallback(Entry entry);

        [Conditional("UTIMER_DIAGNOSTICS")]
        partial void FinishMeasurement();

#if UTIMER_DIAGNOSTICS
        /// <summary>每个实例独立统计。阈值只用于报告，不限制任务调度。</summary>
        public TimerDiagnostics Diagnostics { get; } = new TimerDiagnostics();

        partial void TrackRegistration(ref Entry entry)
        {
            entry.Depth = Diagnostics.CurrentDepth + 1;
            Diagnostics.Register(callbacks.Count, entry.Depth);
        }

        partial void TrackPending() => Diagnostics.UpdatePending(callbacks.Count);
        partial void StartMeasurement() => Diagnostics.BeginDispatch();
        partial void TrackCallback(Entry entry) => Diagnostics.BeginCallback(callbacks.Count, entry.Depth);
        partial void FinishMeasurement() => Diagnostics.EndDispatch();
#endif
    }

#if UTIMER_DIAGNOSTICS
    public enum TimerMetric
    {
        PendingTasks,
        NestingDepth,
        CallbacksPerDispatch,
        DispatchMilliseconds
    }

    /// <summary>
    /// 开发期诊断。阈值设为 0 可关闭对应告警。连续超限只通知一次，恢复后可再次触发。
    /// 根任务深度为 1，回调创建的子任务继承父深度加 1。周期任务重复执行不增加深度。
    /// </summary>
    public sealed class TimerDiagnostics
    {
        public int PendingLimit { get; set; } = 1024;
        public int CallbackLimit { get; set; } = 256;
        public int DepthLimit { get; set; } = 16;
        public double DispatchBudgetMs { get; set; } = 4;

        public int PendingCount { get; private set; }
        public int PeakPendingCount { get; private set; }
        public int PeakDepth { get; private set; }
        public int LastCallbackCount { get; private set; }
        public double LastDispatchMs { get; private set; }
        public int WarningCount { get; private set; }

        /// <summary>依次传递指标、实测值、阈值。由宿主决定如何记录，调度器不拼接字符串或装箱。</summary>
        public Action<TimerMetric, double, double> OnWarning { get; set; }

        internal int CurrentDepth { get; private set; }
        private long started;
        private int calls;
        private bool busy, deep, burst, slow, notifying;

        internal void Register(int count, int depth)
        {
            UpdatePending(count);
            PeakDepth = Math.Max(PeakDepth, depth);
            Check(ref deep, TimerMetric.NestingDepth, depth, DepthLimit);
        }

        internal void UpdatePending(int count)
        {
            PendingCount = count;
            PeakPendingCount = Math.Max(PeakPendingCount, count);
            Check(ref busy, TimerMetric.PendingTasks, count, PendingLimit);
        }

        internal void BeginDispatch()
        {
            calls = 0;
            started = Stopwatch.GetTimestamp();
        }

        internal void BeginCallback(int pending, int depth)
        {
            CurrentDepth = depth;
            calls++;
            UpdatePending(pending);
        }

        internal void EndDispatch()
        {
            CurrentDepth = 0;
            LastCallbackCount = calls;
            LastDispatchMs = (Stopwatch.GetTimestamp() - started) * 1000d / Stopwatch.Frequency;
            Check(ref burst, TimerMetric.CallbacksPerDispatch, calls, CallbackLimit);
            Check(ref slow, TimerMetric.DispatchMilliseconds, LastDispatchMs, DispatchBudgetMs);
        }

        private void Check(ref bool active, TimerMetric metric, double value, double limit)
        {
            bool exceeded = limit > 0 && value > limit;
            bool notify = exceeded && !active;
            active = exceeded;
            if (!notify || notifying)
                return;

            WarningCount++;
            if (OnWarning == null)
                return;

            notifying = true;
            try { OnWarning(metric, value, limit); }
            catch (Exception) { /* 诊断出口失败不能影响调度。 */ }
            finally { notifying = false; }
        }
    }
#endif
}
