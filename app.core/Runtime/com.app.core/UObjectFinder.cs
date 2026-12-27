#nullable enable
using System.Reflection;
using UnityEngine;

public static class UObjectFinder
{
    private static readonly System.Func<int, UnityEngine.Object?> s_nullFunc = static _ => null;
    private static System.Func<int, UnityEngine.Object?>? s_findObjectFromInstanceIdFunc;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Init()
    {
        if (s_findObjectFromInstanceIdFunc != null)
        {
            return;
        }

        var methodInfo = typeof(UnityEngine.Object).GetMethod("FindObjectFromInstanceID", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);

        if (methodInfo != null)
        {
            s_findObjectFromInstanceIdFunc = (System.Func<int, UnityEngine.Object?>)System.Delegate.CreateDelegate(typeof(System.Func<int, UnityEngine.Object?>), methodInfo);
        }

        bool _findObjectSuc = s_findObjectFromInstanceIdFunc != null;
        if (!_findObjectSuc)
        {
            s_findObjectFromInstanceIdFunc = s_nullFunc;
            Debug.LogError("Failed to find method: FindObjectFromInstanceID");
        }
    }

    public static UnityEngine.Object? FindObjectFromInstanceID(int instanceID)
    {
        if (instanceID == 0)
        {
            return null;
        }

        if (s_findObjectFromInstanceIdFunc == null)
        {
            Init();
        }

        return s_findObjectFromInstanceIdFunc!(instanceID);
    }
}
