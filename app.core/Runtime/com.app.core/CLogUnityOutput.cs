using UnityEngine;
using LogType = XLogger.LogType;

internal static class UnityCLogOutput
{
#if UNITY_EDITOR
    [UnityEditor.InitializeOnLoadMethod]
#endif
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void Initialize()
    {
        CLog.Init(Write);
    }

    private static void Write(LogType level, string module, string message)
    {
        var text = $"[{module}] {message}";
        if (level == LogType.Error || level == LogType.Fatal)
            Debug.LogError(text);
        else
            Debug.Log(text);
    }
}
