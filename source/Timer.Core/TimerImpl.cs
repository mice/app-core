using System;
using System.Collections.Generic;
using System.Threading;

namespace Timer
{
    /// <summary>
    /// 创建线程负责驱动、回调和释放，Unity 中使用主线程。
    /// 其他线程可提交注册、取消和清空请求，在下次遍历前按入队顺序处理。
    /// </summary>
    public sealed partial class TimerImpl : ITimer, IDisposable
    {
        private struct Entry
        {
            public uint Id;
            // 周期沿用 API 的 float 精度。绝对截止点使用 double，避免长时间运行后丢失毫秒精度。
            public float Period;
            public double Due;
#if UTIMER_DIAGNOSTICS
            public int Depth;
#endif
        }

        private readonly ITimerDriver driver;
        private readonly Action<Exception> reportError;
        private readonly Dictionary<uint, Action> callbacks;
        private readonly List<Entry> timed;
        private readonly List<Entry> frames;
        private readonly List<Entry> ends;
        private readonly List<Entry> ready;
        private double now;
        private long lastId;
        private bool dispatching;
        private volatile bool disposed;

        /// <summary>
        /// 驱动为空时实例不接受任务，所有登记方法返回 0，避免保留永远无法执行的回调。
        /// 业务回调异常仅通知可选的 reportError，未配置时直接继续分发。
        /// </summary>
        public TimerImpl(ITimerDriver driver, Action<Exception> reportError = null)
            : this(driver, 256, 64, 256, reportError)
        {
        }

        /// <summary>
        /// 在初始化时预留容量，低于 1 的参数沿用默认值。容量不是上限，超出时容器仍会扩容。
        /// </summary>
        /// <param name="driver">由宿主在创建线程推进的驱动。</param>
        /// <param name="taskCapacity">同时存活的回调数，默认 256。</param>
        /// <param name="phaseCapacity">时间、帧开始、帧末及待分发列表各自的容量，默认 64。</param>
        /// <param name="requestCapacity">后台请求双缓冲区各自的容量，默认 256。取消也占一个请求。</param>
        /// <param name="reportError">可选的业务回调错误处理器。</param>
        public TimerImpl(ITimerDriver driver, int taskCapacity, int phaseCapacity, int requestCapacity,
            Action<Exception> reportError = null)
        {
            if (taskCapacity < 1) taskCapacity = 256;
            if (phaseCapacity < 1) phaseCapacity = 64;
            if (requestCapacity < 1) requestCapacity = 256;
            callbacks = new Dictionary<uint, Action>(taskCapacity);
            timed = new List<Entry>(phaseCapacity);
            frames = new List<Entry>(phaseCapacity);
            ends = new List<Entry>(phaseCapacity);
            ready = new List<Entry>(phaseCapacity);
            incoming = new List<Request>(requestCapacity);
            batch = new List<Request>(requestCapacity);

            this.driver = driver;
            this.reportError = reportError;
            if (driver == null)
                return;

            driver.OnTick += Tick;
            driver.OnFrame += ProcessFrame;
            driver.OnEndOfFrame += ProcessEndOfFrame;
        }

        public uint SetTimeOut(Action action, float second)
        {
            if (!TimerValidation.IsValidDelta(second))
                return 0;
            return second == 0 ? NextFrame(action) : Schedule(Kind.Timeout, action, second);
        }

        public uint SetInterval(Action action, float intervalInSec)
        {
            if (!(intervalInSec > 0) || float.IsInfinity(intervalInSec))
                return 0;

            return Schedule(Kind.Interval, action, intervalInSec);
        }

        public uint NextFrame(Action action) => Schedule(Kind.Frame, action);
        public uint EndOfFrame(Action action) => Schedule(Kind.End, action);

        private uint Schedule(Kind kind, Action action, float seconds = 0)
        {
            if (driver == null || disposed || action == null)
                return 0;

            // 在入队前分配唯一 ID，后台调用者可以立即取消。禁止回绕后误用旧 ID。
            long id = Interlocked.Increment(ref lastId);
            if (id > uint.MaxValue)
                return 0;

            var request = new Request { Kind = kind, Id = (uint)id, Action = action, Seconds = seconds };
            if (!IsOwner)
                return Enqueue(request) ? request.Id : 0;

            Register(request);
            return request.Id;
        }

        private void Register(in Request request)
        {
            var queue = request.Kind == Kind.Frame ? frames : request.Kind == Kind.End ? ends : timed;
            callbacks.Add(request.Id, request.Action);
            var entry = new Entry
            {
                Id = request.Id,
                Due = now + request.Seconds,
                Period = request.Kind == Kind.Interval ? request.Seconds : 0
            };
            TrackRegistration(ref entry);
            queue.Add(entry);
        }

        public uint ClearTimer(uint timeID)
        {
            if (timeID == 0 || disposed)
                return 0;
            if (!IsOwner)
                Enqueue(new Request { Kind = Kind.Cancel, Id = timeID });
            else if (!Cancel(timeID))
                CancelPending(timeID);
            return 0;
        }

        private bool Cancel(uint id)
        {
            if (!callbacks.Remove(id))
                return false;
            TrackPending();
            return true;
        }

        public void Clear()
        {
            if (disposed)
                return;
            if (!IsOwner)
            {
                Enqueue(new Request { Kind = Kind.Clear });
                return;
            }
            DiscardRequests();
            ClearActive();
        }

        private void ClearActive()
        {
            callbacks.Clear();
            timed.Clear();
            frames.Clear();
            ends.Clear();
            ready.Clear();
            TrackPending();
        }

        private void Tick(double deltaTime)
        {
            if (TimerValidation.IsValidDelta(deltaTime))
                Dispatch(timed, deltaTime);
        }

        private void ProcessFrame() => Dispatch(frames, 0);
        private void ProcessEndOfFrame() => Dispatch(ends, 0);

        private void Dispatch(List<Entry> queue, double deltaTime)
        {
            // 递归推进会改写当前批次，必须在修改时钟、队列之前忽略整次信号。
            if (!IsOwner || disposed || dispatching || double.IsInfinity(now + deltaTime))
                return;

            if (!hasRequests && queue.Count == 0)
            {
                now += deltaTime;
                return;
            }

            dispatching = true;
            StartMeasurement();
            try
            {
                DrainRequests();
                now += deltaTime;
                // Finish scanning before calling user code. A callback can clear any queue.
                int kept = 0;
                for (int i = 0; i < queue.Count; i++)
                {
                    var entry = queue[i];
                    if (!callbacks.ContainsKey(entry.Id))
                        continue;

                    if (entry.Due <= now)
                    {
                        ready.Add(entry);
                        if (entry.Period == 0)
                            continue;

                        // Skip missed periods in constant time, retaining the original phase.
                        double late = now - entry.Due;
                        entry.Due = now + (entry.Period - late % entry.Period);
                    }
                    queue[kept++] = entry;
                }
                queue.RemoveRange(kept, queue.Count - kept);

                for (int i = 0; i < ready.Count; i++)
                {
                    var entry = ready[i];
                    if (!callbacks.TryGetValue(entry.Id, out var callback))
                        continue;
                    if (entry.Period == 0)
                        callbacks.Remove(entry.Id);

                    TrackCallback(entry);
                    try
                    {
                        callback();
                    }
                    catch (Exception error)
                    {
                        try { reportError?.Invoke(error); }
                        catch (Exception) { /* 错误处理器自身失败也不能中断同批任务。 */ }
                    }
                }
            }
            finally
            {
                ready.Clear();
                FinishMeasurement();
                dispatching = false;
            }
        }

        public void Dispose()
        {
            if (!IsOwner || disposed)
                return;

            disposed = true;
            DiscardRequests();
            if (driver != null)
            {
                driver.OnTick -= Tick;
                driver.OnFrame -= ProcessFrame;
                driver.OnEndOfFrame -= ProcessEndOfFrame;
            }
            ClearActive();
        }
    }
}
