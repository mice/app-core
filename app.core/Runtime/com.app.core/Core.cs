using UnityEngine;

public interface IResourceRequest
{
    bool isCompleted { get; }
    bool isError { get; }

    string category { get; }
    //as packageName
    string assetName { get; }

    string[] resourceNames {  get; }

    UnityEngine.Object loadedObj { get; }
}


public interface IResourceProvider
{
    /// <summary>在 Unity 主线程发起普通资源加载并实例化。每次调用对应一个独立的逻辑请求。</summary>
    /// <param name="cat">资源分类，对应请求的 <c>category</c>。</param>
    /// <param name="res">资源名称，对应请求的 <c>assetName</c>。</param>
    /// <param name="container">实例的父节点，可为 <see langword="null"/>。</param>
    /// <param name="callBack">在 Unity 主线程通知完成。成功和失败均传回原请求，禁止传入空请求。</param>
    /// <returns>非空请求。返回时检查 <c>isCompleted</c>，同步完成时可直接读取最终结果。</returns>
    /// <remarks>
    /// 同步完成时允许在返回前回调一次，返回后不得再回调。调用方只处理一次结果。
    /// 异步完成时先更新请求状态，再于返回后调用已提供的回调一次。合并底层加载也须逐个完成逻辑请求。
    /// 成功时 <c>isCompleted = true</c>、<c>isError = false</c>，<c>loadedObj</c> 为有效的
    /// <see cref="GameObject"/>，使用结束后交还本提供者的 <see cref="Despawn"/>。
    /// 失败时 <c>isCompleted = true</c>、<c>isError = true</c>、<c>loadedObj = null</c>。
    /// </remarks>
    IResourceRequest LoadAndInst(string cat, string res, Transform container,
        System.Action<IResourceRequest> callBack);

    /// <summary>在 Unity 主线程提交实体加载请求，提供者可根据标记控制优先级和并发量。</summary>
    /// <param name="cat">资源分类，对应请求的 <c>category</c>。</param>
    /// <param name="res">资源名称，对应请求的 <c>assetName</c>。</param>
    /// <param name="container">实例的父节点，可为 <see langword="null"/>。</param>
    /// <param name="callBack">在 Unity 主线程通知完成。成功和失败均传回原请求，异步交还调度权时可传入空请求。</param>
    /// <param name="mark">本次请求的实体调度标记。无需实体调度时使用普通重载。</param>
    /// <returns>非空请求。返回时 <c>isCompleted</c> 表示是否已同步完成。</returns>
    /// <remarks>
    /// 成功、失败和实例归还遵循普通重载的约定。同步完成时允许在返回前回调一次，返回后不得再回调。
    /// 异步完成时先更新请求状态，再于返回后调用已提供的回调一次。
    /// 若调度器支持降级，可用 <c>callBack(null)</c> 结束此次异步调度，不交付实例，原请求不得再次回调。
    /// 该信号仅用于交还调度权。调用方若仍需要此资源，可通过普通重载发起新请求。
    /// </remarks>
    IResourceRequest LoadAndInst(string cat, string res, Transform container,
        System.Action<IResourceRequest> callBack,
        IRequestMark mark);

    void LoadASync<T>(string pack, string resName, System.Action<int, T> OnComplete) where T : UnityEngine.Object;

    void Despawn(GameObject gObject);
}

public interface IPoolManager
{
    bool NeedPool(string url);
    bool IsInPool(string url);
    void Despawn(GameObject gObject);
    GameObject TrySpawn(string url, Transform container);
    void AddPoolSetting(string url);
    bool TryGetValue(string url, out IPoolSettingProvider provider);
    bool TryGetValue(int instanceID, out IPoolSettingProvider provider);
    void ClearPool();
    void DestroyPools();
}

public interface IPoolSettingProvider
{
    bool IsInPool(string url);

    void SetPrefab(GameObject prefab);
    GameObject Spawn(Transform container);

    void Despawn(GameObject gObj);
    /// <summary>
    /// 0为:
    /// 1为:prefab
    /// 2为:instance
    /// 3为:both
    /// </summary>
    void Clear(int flags);
}

/// <summary>
/// work as dictionary;
/// </summary>
public interface IObjectSet 
{
    bool ContainsKey(int instanceID);
    void Set(int instanceID, IPoolSettingProvider provider);
    void Clear();
    bool TryGetValue(int instanceID, out IPoolSettingProvider value);
}
