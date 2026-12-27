using System;
using App.Core.Internal;
using UnityEngine;
using UnityEngine.LowLevel;
using UnityEngine.PlayerLoop;

namespace Timer
{
    /// <summary>显式启用的 Unity 驱动。缺少所需帧阶段时停用，不覆盖现有 PlayerLoop。</summary>
    [DisallowMultipleComponent]
    public sealed class UnityTimerDriver : MonoBehaviour, ITimerDriver
    {
        public event Action<double> OnTick;
        public event Action OnFrame;
        public event Action OnEndOfFrame;

        private PlayerLoopSystem begin;
        private PlayerLoopSystem end;
        private bool installed;
        private bool frameOpen;

        private void OnEnable()
        {
            if (installed || !Application.isPlaying)
                return;

            var loop = PlayerLoop.GetCurrentPlayerLoop();
            var late = Array.Find(loop.subSystemList ?? Array.Empty<PlayerLoopSystem>(),
                system => system.type == typeof(PostLateUpdate));
            begin = new PlayerLoopSystem { type = typeof(UnityTimerDriver), updateDelegate = BeginFrame };
            end = new PlayerLoopSystem { type = typeof(UnityTimerDriver), updateDelegate = EndFrame };

            // Run before script Update and after Unity's built-in post-render callbacks.
            if (late.type == null || !PlayerLoopUtils.InsertSystem<Update>(ref loop, begin, 0) ||
                !PlayerLoopUtils.InsertSystem<PostLateUpdate>(ref loop, end, late.subSystemList?.Length ?? 0))
            {
                enabled = false;
                Debug.LogWarning("UnityTimerDriver disabled. PlayerLoop requires Update and PostLateUpdate.", this);
                return;
            }

            PlayerLoop.SetPlayerLoop(loop);
            installed = true;
        }

        private void OnDisable()
        {
            if (!installed)
                return;

            installed = false;
            frameOpen = false;
            var loop = PlayerLoop.GetCurrentPlayerLoop();
            PlayerLoopUtils.RemoveSystem(ref loop, begin);
            PlayerLoopUtils.RemoveSystem(ref loop, end);
            PlayerLoop.SetPlayerLoop(loop);
        }

        private void BeginFrame()
        {
            // The current loop may still contain delegates removed earlier this frame.
            if (!installed)
                return;

            frameOpen = true;
            OnFrame?.Invoke();
            if (frameOpen)
                OnTick?.Invoke(Time.deltaTime);
        }

        private void EndFrame()
        {
            if (!frameOpen)
                return;

            frameOpen = false;
            OnEndOfFrame?.Invoke();
        }
    }
}
