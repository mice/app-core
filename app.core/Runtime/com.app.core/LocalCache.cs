public static class LocalCache
{
    private static LocalCacheImp DefaultInstance { get; } = new LocalCacheImp();

    public static ILocalCache Instance => DefaultInstance;

    public static string userKeyPrefix = string.Empty;
    public static string globalKeyPrefix = "mt";

    public static void UpdateAutoFlush() => DefaultInstance.UpdateAutoFlush();

    public static void FlushCache() => Instance.FlushCache();

    public static bool HasLocalKey(string key) => Instance.HasLocalKey(key);

    public static void DeleteLocalKey(string key) => Instance.DeleteLocalKey(key);

    public static bool HasGlobalKey(string key) => Instance.HasGlobalKey(key);

    public static void DeleteGlobalKey(string key) => Instance.DeleteGlobalKey(key);

    /// <summary>
    /// 用户绑定,
    /// </summary>
    /// <param name="key"></param>
    /// <param name="defaultVal"></param>
    /// <returns></returns>
    public static int GetLocalInt(string key, int defaultVal = 0) => Instance.GetLocalInt(key, defaultVal);

    public static float GetLocalFloat(string key) => Instance.GetLocalFloat(key);

    public static string GetLocalString(string key, string defaultVal = "") => Instance.GetLocalString(key, defaultVal);

    public static void SetLocalString(string key, string val) => Instance.SetLocalString(key, val);

    public static void SetLocalInt(string key, int val) => Instance.SetLocalInt(key, val);

    public static void SetLocalFloat(string key, float val) => Instance.SetLocalFloat(key, val);

    public static void SetGlobalString(string key, string val) => Instance.SetGlobalString(key, val);

    /// <summary>
    /// 全局绑定,与用户ID无关.
    /// </summary>
    /// <param name="key"></param>
    /// <param name="defaultVal"></param>
    /// <returns></returns>
    public static string GetGlobalString(string key, string defaultVal = "") => Instance.GetGlobalString(key, defaultVal);

    public static int GetGlobalInt(string key, int defaultVal = 0) => Instance.GetGlobalInt(key, defaultVal);

    public static void SetGlobalInt(string key, int val) => Instance.SetGlobalInt(key, val);
}
