public interface ILocalCache
{
    void FlushCache();
    bool HasLocalKey(string key);
    void DeleteLocalKey(string key);
    bool HasGlobalKey(string key);
    void DeleteGlobalKey(string key);
    int GetLocalInt(string key, int defaultVal = 0);
    float GetLocalFloat(string key);
    string GetLocalString(string key, string defaultVal = "");
    void SetLocalString(string key, string val);
    void SetLocalInt(string key, int val);
    void SetLocalFloat(string key, float val);
    void SetGlobalString(string key, string val);
    string GetGlobalString(string key, string defaultVal = "");
    int GetGlobalInt(string key, int defaultVal = 0);
    void SetGlobalInt(string key, int val);
}
