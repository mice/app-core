using UnityEngine;
using System.Collections.Generic;


public sealed class LocalCacheImp : ILocalCache
{
    private const float AutoFlushDelaySeconds = 1f;
    private const int AutoFlushDirtyThreshold = 16;

    private readonly Dictionary<string, string> _strDict = new Dictionary<string, string>();
    private readonly Dictionary<string, int> _intDict = new Dictionary<string, int>();
    private readonly Dictionary<string, float> _floatDict = new Dictionary<string, float>();
    private readonly Dictionary<string, bool> _keyDict = new Dictionary<string, bool>();

    private bool _hasDirtyChanges;
    private int _dirtyChangeCount;
    private float _nextFlushTime;

    internal LocalCacheImp()
    {
    }

    private static bool _CheckPermission() {
        return true;
    }

    public void FlushCache(){
        if(!_CheckPermission()) {
            return ;
        }

        foreach(var pairs in _strDict) {
            PlayerPrefs.SetString(pairs.Key, pairs.Value);
        }
        foreach(var pairs in _intDict) {
            PlayerPrefs.SetInt(pairs.Key, pairs.Value);
        }
        foreach(var pairs in _floatDict) {
            PlayerPrefs.SetFloat(pairs.Key, pairs.Value);
        }
        PlayerPrefs.Save();
        _hasDirtyChanges = false;
        _dirtyChangeCount = 0;
    }

    private static string _GetUserKey(string key)
    {
        return string.Format("{0}_{1}", LocalCache.userKeyPrefix, key);
    }

    public bool HasLocalKey(string key)
    {
        if(!_CheckPermission()) {
            return _keyDict.ContainsKey(_GetUserKey(key));
        }
        return PlayerPrefs.HasKey(_GetUserKey(key));
    }

    public void DeleteLocalKey(string key) {
        key = _GetUserKey(key);
        if(!_CheckPermission()) {
            DeleteCachedKey(key);
            return;
        }
        PlayerPrefs.DeleteKey(key);
        MarkDirty();
    }

    public bool HasGlobalKey(string key)
    {
        if(!_CheckPermission()) {
            return _keyDict.ContainsKey(_GetGlobalKey(key));
        }
        return PlayerPrefs.HasKey(_GetGlobalKey(key));
    }

    public void DeleteGlobalKey(string key) {
        key = _GetGlobalKey(key);
        if(!_CheckPermission()) {
            DeleteCachedKey(key);
            return;
        }
        PlayerPrefs.DeleteKey(key);
        MarkDirty();
    }

    /// <summary>
    /// 用户绑定,
    /// </summary>
    /// <param name="key"></param>
    /// <param name="defaultVal"></param>
    /// <returns></returns>
    public int GetLocalInt(string key, int defaultVal = 0)
    {
        key = _GetUserKey(key);
        if(!_CheckPermission()) {
            if(_intDict.ContainsKey(key)) {
                return _intDict[key];
            }
            return defaultVal;
        }
        return PlayerPrefs.GetInt(key, defaultVal);
    }

    public float GetLocalFloat(string key)
    {
        key = _GetUserKey(key);
        if(!_CheckPermission()) {
            if(_floatDict.ContainsKey(key)) {
                return _floatDict[key];
            }
            return 0f;
        }
        return PlayerPrefs.GetFloat(key, 0f);
    }

    public string GetLocalString(string key, string defaultVal = "")
    {
        key = _GetUserKey(key);
        if(!_CheckPermission()) {
            if(_strDict.ContainsKey(key)) {
                return _strDict[key];
            }
            return defaultVal;
        }
        return PlayerPrefs.GetString(key, defaultVal);
    }

    public void SetLocalString(string key, string val)
    {
        key = _GetUserKey(key);
        if(!_CheckPermission()) {
            _strDict[key] = val;
            _keyDict[key] = true;
            MarkDirty();
            return ;
        }
        PlayerPrefs.SetString(key, val);
        MarkDirty();
    }

    public void SetLocalInt(string key, int val)
    {
        key = _GetUserKey(key);
        if(!_CheckPermission()) {
            _intDict[key] = val;
            _keyDict[key] = true;
            MarkDirty();
            return ;
        }
        PlayerPrefs.SetInt(key, val);
        MarkDirty();
    }

    public void SetLocalFloat(string key, float val)
    {
        key = _GetUserKey(key);
        if(!_CheckPermission()) {
            _floatDict[key] = val;
            _keyDict[key] = true;
            MarkDirty();
            return ;
        }
        PlayerPrefs.SetFloat(key, val);
        MarkDirty();
    }

    private static string _GetGlobalKey(string key)
    {
        return string.Format("{0}_{1}", LocalCache.globalKeyPrefix, key);
    }

    public void SetGlobalString(string key, string val)
    {
        key = _GetGlobalKey(key);

        if(!_CheckPermission()) {
            _strDict[key] = val;
            _keyDict[key] = true;
            MarkDirty();
            return ;
        }
        PlayerPrefs.SetString(key, val);
        MarkDirty();
    }

    /// <summary>
    /// 全局绑定,与用户ID无关.
    /// </summary>
    /// <param name="key"></param>
    /// <param name="defaultVal"></param>
    /// <returns></returns>
    public string GetGlobalString(string key, string defaultVal = "")
    {
        key = _GetGlobalKey(key);

        if(!_CheckPermission()) {
            if(_strDict.ContainsKey(key)) {
                return _strDict[key];
            }
            return defaultVal;
        }
        return PlayerPrefs.GetString(key, defaultVal);
    }

    public int GetGlobalInt(string key, int defaultVal = 0)
    {
        key = _GetGlobalKey(key);
        if(!_CheckPermission()) {
            if(_intDict.ContainsKey(key)) {
                return _intDict[key];
            }
            return defaultVal;
        }
        return PlayerPrefs.GetInt(key, defaultVal);
    }

    public void SetGlobalInt(string key, int val)
    {
        key = _GetGlobalKey(key);
        if(!_CheckPermission()) {
            _intDict[key] = val;
            _keyDict[key] = true;
            MarkDirty();
            return ;
        }
        PlayerPrefs.SetInt(key, val);
        MarkDirty();
    }

    private void MarkDirty()
    {
        _hasDirtyChanges = true;
        _dirtyChangeCount++;

        if(_dirtyChangeCount >= AutoFlushDirtyThreshold) {
            _nextFlushTime = Time.realtimeSinceStartup;
            return;
        }

        _nextFlushTime = Time.realtimeSinceStartup + AutoFlushDelaySeconds;
    }

    internal void UpdateAutoFlush()
    {
        if(!_hasDirtyChanges) {
            return;
        }
        if(Time.realtimeSinceStartup < _nextFlushTime) {
            return;
        }
        FlushCache();
    }

    private void DeleteCachedKey(string key)
    {
        _strDict.Remove(key);
        _intDict.Remove(key);
        _floatDict.Remove(key);
        _keyDict.Remove(key);
        MarkDirty();
    }
}
