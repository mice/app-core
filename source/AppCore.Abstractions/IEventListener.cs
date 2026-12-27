using System;

/// <summary>
/// Event registration and dispatch implementation used by <c>EventUtils</c>.
/// Implementations may delegate to a project event system such as Signals.
/// </summary>
public interface IEventListener
{
    Delegate AddListener(string eventName, Action listener);
    Delegate AddListener<T>(string eventName, Action<T> listener);
    Delegate AddListener<T1, T2>(string eventName, Action<T1, T2> listener);
    Delegate AddListener<T1, T2, T3>(string eventName, Action<T1, T2, T3> listener);

    void RemoveListener(Delegate listener);

    void Dispatch(string eventName);
    void Dispatch<T>(string eventName, T param);
    void Dispatch<T1, T2>(string eventName, T1 param1, T2 param2);
    void Dispatch<T1, T2, T3>(string eventName, T1 param1, T2 param2, T3 param3);
}
