using System.Collections.Generic;
using UnityEngine;
using System;

/// <summary>持有一个当前资源结果，并管理同一使用周期内的资源切换和在途请求。</summary>
/// <remarks>
/// <para>
/// 常规用法是“字段为空时创建并 Init，存在时直接 Load 新的 category/url”。
/// 普通资源切换不需要 Despawn 后重新 Spawn，也不需要调用方另设请求 generation/token：
/// 本类按 category/url 选择结果、复用匹配的在途请求，并归还已经不再需要的结果。
/// 例如 A 尚未完成时切换到 B，再切回 A，会继续使用原来在途的 A 请求。
/// 需要资源绑定标记时，在 Load 前调用 BindEntity；不需要标记时可传入 null 清除它。
/// </para>
/// <code>
/// if (loader == null)
/// {
///     loader = LoadObjectProxy.Spawn();
///     loader.Init(parent, OnLoaded, OnReturning, resourceProvider);
/// }
/// loader.Load(category, url);
///
/// // 所有者结束使用时，先摘除自己的字段，再交给 Despawn 管理释放和晚到结果。
/// var retired = loader;
/// loader = null;
/// if (retired != null) LoadObjectProxy.Despawn(retired);
/// </code>
/// <para>
/// 完成回调读取传入代理的 Target，并检查宿主仍有效、代理仍是自己持有的实例；
/// Target 可能因加载失败而为 null。OnDespawn 在资源真正归还前通知，既可能对应旧的当前结果，
/// 也可能对应晚到的非当前结果。调用方只清理该实例关联的显示状态，不能无条件清理当前显示，
/// 也不要在回调中再次归还资源，资源由本类通过获取它的 ResLoader 归还。
/// </para>
/// <para>
/// 调用方和资源提供者应在 Unity 主线程上调用及回调，本类不负责线程切换。
/// Load 可能同步执行完成或释放回调；清理回调应只负责清理，不在同一加载调用栈中嵌套 Load，
/// 不应假定任意回调中的再次加载、清空或释放都是安全的。
/// </para>
/// </remarks>
public class LoadObjectProxy
{
    internal struct ResultNode
    {
        internal string Url;
        internal string Cat;
        internal Transform Target;

        public ResultNode(string cat,string url,Transform target)
        {
            this.Cat = cat;this.Url = url;this.Target = target;
        }
    }

    public Transform Container {get;private set;}
    public Action<LoadObjectProxy> OnLoadComplete{ get; private set;}
    private bool despawnPending;
    public Action<GameObject> OnDespawn{ get; private set;}
    public Transform Target => Result?.Target;
    private System.Nullable<ResultNode> Result { get; set; }
    public string Url{get;private set;}
    public string Cat{get;private set;}
    private List<PendingRequest> UnCompleteList { get; } = new List<PendingRequest>();
    public bool HasEntityBind=>this.entityBind.HasValue;
    public bool IsLoading => UnCompleteList.Count > 0 && InLoading(Cat, Url);
    public bool IsTarget(string cat,string url)=> Url==url && Cat == cat;
    public bool IsResultTarget(string cat,string url)=>Result!=null && Result.Value.Url == url && Result.Value.Cat == cat && Result.Value.Target!=null;
    //确保不为Null;
    public static IResourceProvider DefaultResLoader;
    public IResourceProvider ResLoader;
    /// <summary>首次使用时设置挂载节点、回调及资源提供者；后续普通资源切换直接调用 Load。</summary>
    /// <remarks>
    /// Init 只替换这些配置，不会清空或重新加载已有结果和在途请求。
    /// 未指定 resLoader 时使用当时的 DefaultResLoader；使用周期内应保持获取和归还的提供者一致。
    /// </remarks>
    public LoadObjectProxy Init(Transform container, Action<LoadObjectProxy> onLoadComplete
        , Action<GameObject> onDespawn = null
        ,IResourceProvider resLoader = null)
    {
        this.Container = container;
        this.OnLoadComplete = onLoadComplete;
        this.OnDespawn = onDespawn;
        this.ResLoader = resLoader ?? DefaultResLoader;
        return this;
    }

    protected struct EntityBindData:IRequestMark
    {
        public System.Object levelData;
        public short entityType;
        public int isImport;
        public EntityBindData(System.Object levelData,short entityType,int isImport)
        {
            this.levelData = levelData;
            this.entityType = entityType;
            this.isImport = isImport;
        }

        internal bool Matches(EntityBindData other) =>
            ReferenceEquals(levelData, other.levelData) &&
            entityType == other.entityType &&
            isImport == other.isImport;
    }

    protected System.Nullable<EntityBindData> entityBind;

    // 实体调度可能回调 null。用每次请求自己的委托定位在途记录，资源键只用于复用和选择结果。
    private sealed class PendingRequest
    {
        public readonly Action<IResourceRequest> Callback;
        public LoadObjectProxy Owner;
        public IResourceProvider Provider;
        public string Cat;
        public string Url;
        public EntityBindData? Binding;

        public PendingRequest() => Callback = Complete;

        // LoadAndInst 返回前的同步回调由 Load 读取返回值处理。
        private void Complete(IResourceRequest request) => Owner?.OnLoaded(this, request);

        public void Release()
        {
            Owner = null;
            Provider = null;
            Cat = Url = null;
            Binding = null;
            DataFactory.Release(this);
        }
    }

    public void BindEntity(System.Object levelData, short entityType,int isImport = 1)
    {
        if (levelData != null)
        {
            entityBind = new EntityBindData(levelData, entityType, isImport);
        }
        else
        {
            entityBind = null;
        }
    }

    /// <summary>在同一代理上选择或加载 category/url；本类负责旧结果归还及在途请求复用。</summary>
    /// <remarks>
    /// 若已有相同资源结果，会立即调用完成回调，不会发起新请求；若相同资源仍在加载，则复用该请求。
    /// 其他请求晚到时由本类归还其结果。调用方需要避免重复应用已就绪结果时，可先检查 IsResultTarget。
    /// </remarks>
    public void Load(string cat, string url)
    {
        if (Result.HasValue)
        {
            var item = Result.Value;
            if (item.Target != null && item.Cat == cat && item.Url == url)
            {
                OnLoadComplete?.Invoke(this);
                return;
            }
            if (item.Target != null)
            {
                OnDespawn?.Invoke(item.Target.gameObject);
                ResLoader.Despawn(item.Target.gameObject);
            }
            Result = null;
        }

        this.Cat = cat;
        this.Url = url;
        if (InLoading(cat, url))
            return;

        var pending = DataFactory.Get<PendingRequest>();
        pending.Provider = ResLoader;
        pending.Cat = cat;
        pending.Url = url;
        pending.Binding = entityBind;
        IResourceRequest request;
        try
        {
            request = entityBind.HasValue
                ? ResLoader.LoadAndInst(cat, url, Container, pending.Callback, entityBind.Value)
                : ResLoader.LoadAndInst(cat, url, Container, pending.Callback);
            if (!request.isCompleted)
            {
                UnCompleteList.Add(pending);
                pending.Owner = this;
                return;
            }
        }
        finally
        {
            if (pending.Owner == null)
                pending.Release();
        }
        OnApplyLoad(request, true);
    }

    private void OnLoaded(PendingRequest pending, IResourceRequest request)
    {
        bool tracked = UnCompleteList.Remove(pending);
        bool current = IsTarget(pending.Cat, pending.Url);
        var provider = pending.Provider;
        var binding = pending.Binding;
        pending.Release();

        // Clear 后代理可能已被重新初始化。旧请求只能向原提供者归还实例。
        if (!tracked)
        {
            if (request != null && !request.isError && request.loadedObj is GameObject go && go != null)
                provider.Despawn(go);
            return;
        }

        if (request == null && binding.HasValue && !despawnPending)
        {
            // 仅当前目标的原绑定仍有效时才降级，其他在途请求继续独立等待。
            if (current && entityBind.HasValue && binding.Value.Matches(entityBind.Value))
            {
                entityBind = null;
                Load(Cat, Url);
            }
            return;
        }

        if (request == null && !binding.HasValue)
            LogLoadWarning($"Should Not Null::{Cat}:{Url}");
        OnApplyLoad(request, current);
    }

    private void OnApplyLoad(IResourceRequest request, bool findTarget)
    {
        var go = GetObject(request);
        if (despawnPending)
        {
            bool lastRequest = UnCompleteList.Count == 0;
            if (go != null)
                ResLoader.Despawn(go);
            if (lastRequest)
                Release();
            return;
        }

        if (findTarget)
        {
            //上一次的
            if (go != null)
            {
                Result = new ResultNode(Cat,Url,go.transform);
            }
            else
            {
                Result = null;
            }

            OnLoadComplete?.Invoke(this);
        }
        else if (go != null)
        {
            OnDespawn?.Invoke(go);
            ResLoader.Despawn(go);
        }
    }

    private GameObject GetObject(IResourceRequest request)
    {
        if (request == null || request.isError || request.loadedObj == null)
        {
            if(!entityBind.HasValue){
                LogLoadWarning($"[LoadObjectProxy]:{request?.assetName} Load Failed");
            }
            return null;
        }
        return request.loadedObj as GameObject;
    }

    [System.Diagnostics.Conditional("ENABLE_LOG")]
    private static void LogLoadWarning(string message)
    {
        UnityEngine.Debug.LogWarning(message);
    }

    public void ClearResult()
    {
        Url = Cat = string.Empty;
        if (Result.HasValue && Result.Value.Target != null)
        {
            OnDespawn?.Invoke(Result.Value.Target.gameObject);
            ResLoader.Despawn(Result.Value.Target.gameObject);
        }
       
        Result = null;
    }

    public void Clear()
    {
        UnCompleteList.Clear(); 
        ClearResult();
        this.Container = null;
        Result = null;
        this.entityBind = null;
        this.OnDespawn = null;
        OnLoadComplete = null;
        despawnPending = false;
    }

    private bool InLoading(string cat, string url)
    {
        foreach (var item in UnCompleteList)
        {
            if (item.Cat == cat && item.Url == url)
            {
                return true;
            }
        }
        return false;
    }

    public static LoadObjectProxy Spawn()
    {
        return DataFactory.Get<LoadObjectProxy>();
    }

    /// <summary>所有者结束使用时归还当前结果并摘除宿主回调；未完成请求的晚到结果仍由本类接收和归还。</summary>
    /// <remarks>
    /// 调用前先清空所有者保存的代理字段。不要为普通 url 切换调用本方法，也不要自行将仍有在途请求的
    /// 代理直接归还 DataFactory，或在 Despawn 后继续通过旧引用使用它。
    /// </remarks>
    public static void Despawn(LoadObjectProxy instance)
    {
        if (instance.UnCompleteList.Count > 0)
        {
            instance.despawnPending = true;
            instance.ClearResult();
            instance.Container = null;
            instance.OnDespawn = null;
            instance.OnLoadComplete = null;
        }
        else
        {
            instance.Release();
        }
    }

    private void Release()
    {
        Clear();
        DataFactory.Release(this);
    }
}
