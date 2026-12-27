
public interface IInitializable<in TParam>
{
    void Initialize(TParam param);
}

/// <summary>
/// 统一约束管理器的初始化与释放生命周期，便于后续系统复用相同入口。
/// </summary>
public interface IManagerLifecycle
{
    bool IsInitialized { get; }

    void Initialize();

    void Dispose();
}