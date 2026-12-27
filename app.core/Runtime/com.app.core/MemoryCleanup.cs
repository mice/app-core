using System;
using System.Collections;
using System.Runtime.CompilerServices;
using System.Threading;
using UnityEngine;

[assembly: InternalsVisibleTo("MemoryCleanup.Tests")]

[Flags]
public enum ResourceUnloadBlockReason
{
    None = 0,
    SceneTransition = 1 << 0,
    ResourceLoading = 1 << 1
}

public enum MemoryCleanupPhase
{
    Idle,
    WaitingForUnload,
    Unloading
}

/// <summary>
/// Coordinates managed garbage collection and Unity unused-asset unloading.
/// Collection APIs must be called from the Unity main thread.
/// </summary>
public static class MemoryCleanup
{
    private const double CollectionInterval = 1d;
    private const int DefaultUnloadEvery = 3;

    private static bool _hasCollected;
    private static double _lastCollectionTime;
    private static int _collectionsSinceUnload;
    private static AsyncOperation _unloadOperation;
    private static ResourceUnloadBlockReason _blockReasons;
    private static int _unloadEvery = DefaultUnloadEvery;

    public static event Action AssetsUnloaded;

    public static MemoryCleanupPhase Phase { get; private set; }

    /// <summary>
    /// Number of accepted managed collections between automatic unused-asset
    /// unload requests. Values less than or equal to two disable automatic
    /// asset unloading while keeping managed collection enabled.
    /// </summary>
    public static int UnloadEvery
    {
        get => _unloadEvery;
        set => _unloadEvery = value;
    }

    public static ResourceUnloadBlockReason BlockReasons => _blockReasons;

    public static bool IsResourceUnloadAllowed =>
        _blockReasons == ResourceUnloadBlockReason.None;

    /// <summary>
    /// True from scheduling until the unload completes or is discarded.
    /// </summary>
    public static bool IsUnloadingAssets =>
        Phase == MemoryCleanupPhase.WaitingForUnload ||
        Phase == MemoryCleanupPhase.Unloading;

    /// <summary>
    /// Performs a rate-limited managed collection. After
    /// <see cref="UnloadEvery"/> accepted collections, unused-asset unloading
    /// is scheduled for the next frame when the threshold is greater than two.
    /// </summary>
    public static void Collect()
    {
        if (!TryEnsureMainThread(nameof(Collect)))
        {
            return;
        }

        if (IsUnloadingAssets)
        {
            return;
        }

        double now = Time.realtimeSinceStartupAsDouble;
        if (!CanCollect(now))
        {
            return;
        }

        GC.Collect();
        MarkCollection(now);

        if (_unloadEvery <= 2)
        {
            _collectionsSinceUnload = 0;
            return;
        }

        _collectionsSinceUnload++;

        if (_collectionsSinceUnload >= _unloadEvery)
        {
            ScheduleAssetUnload();
        }
    }

    /// <summary>
    /// Performs managed collection and schedules unused-asset unloading for
    /// the next frame without applying the normal interval or count threshold.
    /// </summary>
    public static void CollectAndUnload()
    {
        if (!TryEnsureMainThread(nameof(CollectAndUnload)))
        {
            return;
        }

        if (IsUnloadingAssets)
        {
            return;
        }

        GC.Collect();
        MarkCollection(Time.realtimeSinceStartupAsDouble);
        ScheduleAssetUnload();
    }

    public static void DisableResourceUnload(ResourceUnloadBlockReason reason)
    {
        _blockReasons |= reason;
    }

    public static void EnableResourceUnload(ResourceUnloadBlockReason reason)
    {
        _blockReasons &= ~reason;
    }

    private static bool CanCollect(double now)
    {
        double elapsed = now - _lastCollectionTime;
        return !_hasCollected || elapsed < 0d || elapsed >= CollectionInterval;
    }

    private static void MarkCollection(double now)
    {
        _hasCollected = true;
        _lastCollectionTime = now;
    }

    private static void ScheduleAssetUnload()
    {
        if (IsUnloadingAssets)
        {
            return;
        }

        Phase = MemoryCleanupPhase.WaitingForUnload;

        try
        {
            CoroutineRunner.Start(UnloadUnusedAssetsNextFrame());
        }
        catch (Exception exception)
        {
            ResetUnloadState();
            UnityEngine.Debug.LogException(exception);
        }
    }

    private static IEnumerator UnloadUnusedAssetsNextFrame()
    {
        // Spread managed collection and asset unloading across frames.
        yield return null;

        if (!IsResourceUnloadAllowed)
        {
            ResetUnloadState();
            yield break;
        }

        Phase = MemoryCleanupPhase.Unloading;
        if (!TryStartAssetUnload())
        {
            ResetUnloadState();
            yield break;
        }

        yield return _unloadOperation;

        ResetUnloadState();
        RaiseAssetsUnloaded();
    }

    private static bool TryStartAssetUnload()
    {
        try
        {
            _unloadOperation = Resources.UnloadUnusedAssets();
            return _unloadOperation != null;
        }
        catch (Exception exception)
        {
            UnityEngine.Debug.LogException(exception);
            return false;
        }
    }

    private static void ResetUnloadState()
    {
        _unloadOperation = null;
        _collectionsSinceUnload = 0;
        Phase = MemoryCleanupPhase.Idle;
    }

    private static void RaiseAssetsUnloaded()
    {
        Action handlers = AssetsUnloaded;
        if (handlers == null)
        {
            return;
        }

        foreach (Action handler in handlers.GetInvocationList())
        {
            try
            {
                handler();
            }
            catch (Exception exception)
            {
                UnityEngine.Debug.LogException(exception);
            }
        }
    }

    private static bool TryEnsureMainThread(string operation)
    {
        int unityThreadId;

        try
        {
            unityThreadId = UnitySynchronizationContextUtility.UnityThreadId;
        }
        catch (InvalidOperationException exception)
        {
            UnityEngine.Debug.LogError(
                $"MemoryCleanup.{operation} was ignored because the Unity " +
                $"main thread is unavailable. {exception.Message}");
            return false;
        }

        if (Thread.CurrentThread.ManagedThreadId == unityThreadId)
        {
            return true;
        }

        UnityEngine.Debug.LogError(
            $"MemoryCleanup.{operation} must be called from the Unity main " +
            "thread. The request was ignored.");
        return false;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    internal static void ResetState()
    {
        _hasCollected = false;
        _lastCollectionTime = 0d;
        _collectionsSinceUnload = 0;
        _unloadOperation = null;
        _blockReasons = ResourceUnloadBlockReason.None;
        _unloadEvery = DefaultUnloadEvery;
        Phase = MemoryCleanupPhase.Idle;
        AssetsUnloaded = null;
    }
}
