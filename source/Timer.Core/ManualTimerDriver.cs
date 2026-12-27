using System;

namespace Timer
{
    public sealed class ManualTimerDriver : ITimerDriver
    {
        public event Action<double> OnTick;
        public event Action OnFrame;
        public event Action OnEndOfFrame;

        public void BeginFrame() => OnFrame?.Invoke();
        public void EndFrame() => OnEndOfFrame?.Invoke();

        /// <summary>只推进时间。忽略负数、NaN 和无穷大。</summary>
        public void AdvanceTime(double deltaTime)
        {
            if (TimerValidation.IsValidDelta(deltaTime))
                OnTick?.Invoke(deltaTime);
        }

        /// <summary>按帧开始、时间、帧末的顺序推进。增量无效时整帧跳过，避免只执行部分回调。</summary>
        public void AdvanceFrame(double deltaTime)
        {
            if (!TimerValidation.IsValidDelta(deltaTime))
                return;
            BeginFrame();
            OnTick?.Invoke(deltaTime);
            EndFrame();
        }
    }
}
