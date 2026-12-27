using System;
using UnityEngine.Events;

public class UpdateManager : MonoBehaviourSingleton<UpdateManager>
{
    private readonly UnityEvent updateEvent = new UnityEvent();
    private readonly UnityEvent lateUpdateEvent = new UnityEvent();

    /// <summary>注册到 Update。同一回调只在最后注册的阶段执行。</summary>
    public void AddUpdate(UnityAction action)
    {
        RemoveUpdate(action);
        updateEvent.AddListener(action);
    }

    /// <summary>注册到 LateUpdate。同一回调只在最后注册的阶段执行。</summary>
    public void UpdateLateUpdate(UnityAction action)
    {
        RemoveUpdate(action);
        lateUpdateEvent.AddListener(action);
    }

    public void RemoveUpdate(UnityAction action)
    {
        if (action == null)
            throw new ArgumentNullException(nameof(action));

        updateEvent.RemoveListener(action);
        lateUpdateEvent.RemoveListener(action);
    }

    private void Update() => updateEvent.Invoke();

    private void LateUpdate() => lateUpdateEvent.Invoke();

    public void Clear()
    {
        updateEvent.RemoveAllListeners();
        lateUpdateEvent.RemoveAllListeners();
    }
}
