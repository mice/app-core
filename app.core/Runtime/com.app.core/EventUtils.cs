using System;
using System.Collections.Generic;

/// <summary>
/// Stable facade for the application's event API.
/// </summary>
public static class EventUtils
{
    private static readonly IEventListener DefaultImpl = new DefaultEventListener();
    private static IEventListener _impl = DefaultImpl;

    /// <summary>
    /// Installs an event implementation. Passing null restores the default implementation.
    /// </summary>
    public static void SetImpl(IEventListener implementation)
    {
        _impl = implementation ?? DefaultImpl;
    }

    /// <summary>
    /// Restores the default implementation. Kept for compatibility with the original API.
    /// </summary>
    public static void SetImpl()
    {
        _impl = DefaultImpl;
    }

    public static Delegate AddListener(string eventName, Action listener)
    {
        return Implementation.AddListener(eventName, listener);
    }

    public static Delegate AddListener<T>(string eventName, Action<T> listener)
    {
        return Implementation.AddListener(eventName, listener);
    }

    public static Delegate AddListener<T1, T2>(string eventName, Action<T1, T2> listener)
    {
        return Implementation.AddListener(eventName, listener);
    }

    public static Delegate AddListener<T1, T2, T3>(string eventName, Action<T1, T2, T3> listener)
    {
        return Implementation.AddListener(eventName, listener);
    }

    public static Delegate AddListener(Enum eventId, Action listener)
    {
        return AddListener(EventName(eventId), listener);
    }

    public static Delegate AddListener<T>(Enum eventId, Action<T> listener)
    {
        return AddListener(EventName(eventId), listener);
    }

    public static Delegate AddListener<T1, T2>(Enum eventId, Action<T1, T2> listener)
    {
        return AddListener(EventName(eventId), listener);
    }

    public static Delegate AddListener<T1, T2, T3>(Enum eventId, Action<T1, T2, T3> listener)
    {
        return AddListener(EventName(eventId), listener);
    }

    public static void RemoveListener(Delegate listener)
    {
        if (listener != null)
        {
            Implementation.RemoveListener(listener);
        }
    }

    public static void Dispatch(string eventName)
    {
        Implementation.Dispatch(eventName);
    }

    public static void Dispatch<T>(string eventName, T param)
    {
        Implementation.Dispatch(eventName, param);
    }

    public static void Dispatch<T1, T2>(string eventName, T1 param1, T2 param2)
    {
        Implementation.Dispatch(eventName, param1, param2);
    }

    public static void Dispatch<T1, T2, T3>(string eventName, T1 param1, T2 param2, T3 param3)
    {
        Implementation.Dispatch(eventName, param1, param2, param3);
    }

    public static void Dispatch(Enum eventId)
    {
        Dispatch(EventName(eventId));
    }

    public static void Dispatch<T>(Enum eventId, T param)
    {
        Dispatch(EventName(eventId), param);
    }

    public static void Dispatch<T1, T2>(Enum eventId, T1 param1, T2 param2)
    {
        Dispatch(EventName(eventId), param1, param2);
    }

    public static void Dispatch<T1, T2, T3>(Enum eventId, T1 param1, T2 param2, T3 param3)
    {
        Dispatch(EventName(eventId), param1, param2, param3);
    }

    private static IEventListener Implementation
    {
        get { return _impl ?? DefaultImpl; }
    }

    private static string EventName(Enum eventId)
    {
        if (eventId == null)
        {
            throw new ArgumentNullException(nameof(eventId));
        }

        return eventId.ToString();
    }

    private sealed class DefaultEventListener : IEventListener
    {
        private readonly Dictionary<EventKey, List<Delegate>> _handlers =
            new Dictionary<EventKey, List<Delegate>>();

        public Delegate AddListener(string eventName, Action listener)
        {
            return Add(eventName, new Type[0], listener);
        }

        public Delegate AddListener<T>(string eventName, Action<T> listener)
        {
            return Add(eventName, new[] { typeof(T) }, listener);
        }

        public Delegate AddListener<T1, T2>(string eventName, Action<T1, T2> listener)
        {
            return Add(eventName, new[] { typeof(T1), typeof(T2) }, listener);
        }

        public Delegate AddListener<T1, T2, T3>(string eventName, Action<T1, T2, T3> listener)
        {
            return Add(eventName, new[] { typeof(T1), typeof(T2), typeof(T3) }, listener);
        }

        public void RemoveListener(Delegate listener)
        {
            if (listener == null)
            {
                return;
            }

            var emptyKeys = new List<EventKey>();
            foreach (var pair in _handlers)
            {
                pair.Value.Remove(listener);
                if (pair.Value.Count == 0)
                {
                    emptyKeys.Add(pair.Key);
                }
            }

            for (int i = 0; i < emptyKeys.Count; i++)
            {
                _handlers.Remove(emptyKeys[i]);
            }
        }

        public void Dispatch(string eventName)
        {
            Invoke(eventName, new Type[0], null);
        }

        public void Dispatch<T>(string eventName, T param)
        {
            Invoke(eventName, new[] { typeof(T) }, new object[] { param });
        }

        public void Dispatch<T1, T2>(string eventName, T1 param1, T2 param2)
        {
            Invoke(eventName, new[] { typeof(T1), typeof(T2) }, new object[] { param1, param2 });
        }

        public void Dispatch<T1, T2, T3>(string eventName, T1 param1, T2 param2, T3 param3)
        {
            Invoke(eventName, new[] { typeof(T1), typeof(T2), typeof(T3) }, new object[] { param1, param2, param3 });
        }

        private Delegate Add(string eventName, Type[] parameterTypes, Delegate listener)
        {
            ValidateEventName(eventName);
            if (listener == null)
            {
                throw new ArgumentNullException(nameof(listener));
            }

            var key = new EventKey(eventName, parameterTypes);
            List<Delegate> handlers;
            if (!_handlers.TryGetValue(key, out handlers))
            {
                handlers = new List<Delegate>(4);
                _handlers.Add(key, handlers);
            }

            if (!handlers.Contains(listener))
            {
                handlers.Add(listener);
            }

            return listener;
        }

        private void Invoke(string eventName, Type[] parameterTypes, object[] parameters)
        {
            ValidateEventName(eventName);
            List<Delegate> handlers;
            if (!_handlers.TryGetValue(new EventKey(eventName, parameterTypes), out handlers))
            {
                return;
            }

            for (int i = handlers.Count - 1; i >= 0; i--)
            {
                try
                {
                    handlers[i].DynamicInvoke(parameters);
                }
                catch (Exception exception)
                {
                    UnityEngine.Debug.LogException(exception);
                }
            }
        }

        private static void ValidateEventName(string eventName)
        {
            if (eventName == null)
            {
                throw new ArgumentNullException(nameof(eventName));
            }
        }

        private struct EventKey : IEquatable<EventKey>
        {
            private readonly string _name;
            private readonly Type[] _parameterTypes;

            public EventKey(string name, Type[] parameterTypes)
            {
                _name = name;
                _parameterTypes = parameterTypes;
            }

            public bool Equals(EventKey other)
            {
                if (!string.Equals(_name, other._name, StringComparison.Ordinal) ||
                    _parameterTypes.Length != other._parameterTypes.Length)
                {
                    return false;
                }

                for (int i = 0; i < _parameterTypes.Length; i++)
                {
                    if (_parameterTypes[i] != other._parameterTypes[i])
                    {
                        return false;
                    }
                }

                return true;
            }

            public override bool Equals(object obj)
            {
                return obj is EventKey && Equals((EventKey)obj);
            }

            public override int GetHashCode()
            {
                unchecked
                {
                    int hash = _name.GetHashCode();
                    for (int i = 0; i < _parameterTypes.Length; i++)
                    {
                        hash = (hash * 397) ^ _parameterTypes[i].GetHashCode();
                    }

                    return hash;
                }
            }
        }
    }
}
