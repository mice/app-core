using System.Collections.Generic;
using System;
using System.Diagnostics;
using System.IO;
using UnityEngine;
using static DataFactory;

#if UNITY_EDITOR
[assembly: System.Runtime.CompilerServices.InternalsVisibleTo("com.app.core.Editor")]
#endif

namespace Pool
{
#if UNITY_EDITOR
    internal sealed class DataFactoryInspector : MonoBehaviour
    {
        public bool Check;
    }
#endif

    public class DataFactoryImpl: global::DataFactory.IDataFactory
    {
        private static readonly long ResideShrinkIntervalTicks = Stopwatch.Frequency * 180L;

        /// <summary>
        /// 每种类型的对象池与常驻状态在工厂生命周期内基本不会移除，使用引用类型可直接更新状态，
        /// 避免 struct 在 Dictionary 中读取、修改后必须写回的额外复杂度。
        /// </summary>
        private sealed class TypePoolState
        {
            public readonly Queue<object> Queue = new Queue<object>();
            public int MinCount;
            public int MaxCount = int.MaxValue;
            public long LastAccessTimestamp;
        }

        private object _mutex = new object();
        private Dictionary<int, TypePoolState> typePools = new Dictionary<int, TypePoolState>();
        private Dictionary<System.Type, System.Action<object>> resetHandlerDic = new Dictionary<System.Type, System.Action<object>>();
        private readonly Func<long> timestampProvider;
#if UNITY_EDITOR
        /// <summary> for check double release; </summary>
        private HashSet<object> releasedObjects = new HashSet<object>();
#endif
        public DataFactoryImpl() : this(Stopwatch.GetTimestamp)
        {
        }

        public static void Inspect(GameObject gObj)
        {
#if UNITY_EDITOR
            gObj.GetOrAddComponent<DataFactoryInspector>();
#endif
        }

        public DataFactoryImpl(Func<long> timestampProvider)
        {
            this.timestampProvider = timestampProvider ?? throw new ArgumentNullException(nameof(timestampProvider));
        }

        public static DataFactoryImpl Init()
        {
            var factory = new DataFactoryImpl();
            global::DataFactory.SetDataFactory(factory);
            return factory;
        }
        /// <summary>
        /// 获取数据对象，如果没缓存，则创建
        /// </summary>
        /// <typeparam name="T"></typeparam>
        /// <returns></returns>
        public T Get<T>() where T : new()
        {
#if UNITY_EDITOR
            if (typeof(T).IsValueType)
            {
                UnityEngine.Debug.LogError($"Excludes Value Type"); //ValueType不适合Pool
            }else if (typeof(UnityEngine.Object).IsAssignableFrom(typeof(T)))
            {
                UnityEngine.Debug.LogError($"Excludes UnityEngine.Object"); //ValueType不适合Pool
            }
#endif
            lock (_mutex)
            {
                //先找到类的哈希
                int key = typeof(T).GetHashCode();
                TypePoolState poolState = GetOrCreatePoolState(key);
                Queue<object> queue = poolState.Queue;
                //开始获取对象
                if (queue.Count > 0)
                {
                    object obj = queue.Dequeue();
#if UNITY_EDITOR
                    releasedObjects.Remove(obj);
#endif
                    poolState.LastAccessTimestamp = timestampProvider();
                    return (T)obj;
                }
                else
                {
                    poolState.LastAccessTimestamp = timestampProvider();
                    return new T();
                }
            }
        }

        System.Collections.Generic.List<T> global::DataFactory.IDataFactory.GetList<T>()
        {
            return Get<List<T>>();
        }
        
        System.Collections.Generic.HashSet<T> global::DataFactory.IDataFactory.GetHashSet<T>()
        {
            EnsureResetHandler(typeof(HashSet<T>), static obj =>
            {
                ((HashSet<T>)obj).Clear();
            });
            return Get<HashSet<T>>();
        }

        System.Collections.Generic.Dictionary<TKey, TValue> global::DataFactory.IDataFactory.GetDictionary<TKey, TValue>()
        {
            EnsureResetHandler(typeof(Dictionary<TKey, TValue>), static obj =>
            {
                ((Dictionary<TKey, TValue>)obj).Clear();
            });
            return Get<Dictionary<TKey, TValue>>();
        }

        public void ForceClear<T>()
        {
            ForceClearBy(typeof(T));
        }

        /// <summary>
        /// 强制清除某一类对象
        /// </summary>
        /// <typeparam name="T"></typeparam>
        public void ForceClearBy(System.Type type)
        {
            lock (_mutex)
            {
                ClearByKey(type.GetHashCode());
            }
        }

        /// <summary>
        /// 设置类常驻数量
        /// </summary>
        /// <typeparam name="T"></typeparam>
        /// <param name="minResideCount">最少保留数量</param>
        /// <param name="maxCount">对象池缓存上限</param>
        public void SetResideCount<T>(byte minResideCount, short maxCount) where T : class
        {
            if (maxCount < minResideCount)
            {
                throw new ArgumentOutOfRangeException(nameof(maxCount), maxCount, "maxCount cannot be less than minResideCount.");
            }

            int key = typeof(T).GetHashCode();
            TypePoolState poolState = GetOrCreatePoolState(key);
            poolState.MinCount = minResideCount;
            poolState.MaxCount = maxCount;
            poolState.LastAccessTimestamp = timestampProvider();
        }

        /// <summary>
        /// 由外部轮询驱动，收缩长期未访问类型的缓存对象。
        /// </summary>
        public void Poll()
        {
            long now = timestampProvider();
            lock (_mutex)
            {
                foreach (var pair in typePools)
                {
                    TypePoolState state = pair.Value;
                    Queue<object> queue = state.Queue;
                    if (queue.Count <= state.MinCount)
                    {
                        continue;
                    }

                    if (now - state.LastAccessTimestamp < ResideShrinkIntervalTicks)
                    {
                        continue;
                    }

                    int targetCount = state.MinCount + (queue.Count - state.MinCount) / 2;
                    TrimQueue(queue, targetCount);
                    state.LastAccessTimestamp = now;
                }
            }
        }

        private void EnsureResetHandler(System.Type type, System.Action<object> resetHandler)
        {
            lock (_mutex)
            {
                if (!resetHandlerDic.ContainsKey(type))
                {
                    resetHandlerDic[type] = resetHandler;
                }
            }
        }

        private void Reset(object obj)
        {
            if (resetHandlerDic.TryGetValue(obj.GetType(), out var resetHandler))
            {
                resetHandler(obj);
            }else if(obj is IResetable resetable)
            {
                resetable.Reset();
            }
            else if (obj is MemoryStream)
            {
                var ms = obj as MemoryStream;
                ms.Seek(0, SeekOrigin.Begin);
                ms.SetLength(0);
            }
            else if (obj is System.Text.StringBuilder)
            {
                (obj as System.Text.StringBuilder).Length = 0;
            }else if(obj is System.Collections.IList tmpList)
            {
                tmpList.Clear();
            }
        }

        public void Dispose()
        {
            Clear();
        }

        // 说明：除了指定的协议数据，其它数据暂时不走缓存
        public void Release(object obj)
        {
            lock (_mutex)
            {
                if (obj == null) return;
                Reset(obj);
                int key = obj.GetType().GetHashCode();

                if (typePools.TryGetValue(key, out var poolState))
                {
                    if (poolState.Queue.Count < poolState.MaxCount)
                    {
                        poolState.Queue.Enqueue(obj);
                    }
                }
#if UNITY_EDITOR
                if (releasedObjects.Contains(obj))
                {
                    UnityEngine.Debug.LogError($"Double release {obj.GetType()}");
                }
                releasedObjects.Add(obj);
#endif
            }
        }

        void global::DataFactory.IDataFactory.SetResetHandler(System.Type type, System.Action<object> resetHandler)
        {
            lock (_mutex)
            {
                if(resetHandler == null)
                {
                    resetHandlerDic.Remove(type);
                    return;
                }

                resetHandlerDic[type] = resetHandler;
            }
        }

        private void ClearByKey(int key)
        {
            if (!typePools.TryGetValue(key, out var poolState))
            {
                return;
            }

            TrimQueue(poolState.Queue, poolState.MinCount);
        }

        private TypePoolState GetOrCreatePoolState(int key)
        {
            if (!typePools.TryGetValue(key, out var poolState))
            {
                poolState = new TypePoolState();
                typePools[key] = poolState;
            }

            return poolState;
        }

        private void TrimQueue(Queue<object> queue, int targetCount)
        {
            while (queue.Count > targetCount)
            {
                object obj = queue.Dequeue();
#if UNITY_EDITOR
                releasedObjects.Remove(obj);
#endif
            }
        }

        //释放对象池
        public void Clear()
        {
            lock (_mutex)
            {
#if UNITY_EDITOR
                releasedObjects.Clear();
#endif
                var lst = new System.Collections.Generic.List<int>(typePools.Keys);
                int lstCount = lst.Count;

                for (int i = 0; i < lstCount; i++)
                {
                    int key = lst[i];
                    ClearByKey(key);
                }
            }
        }

#if UNITY_EDITOR
        internal void CollectPoolStats(List<(Type Type, int Count, int MinCount)> rows, int threshold)
        {
            lock (_mutex)
            {
                foreach (var pool in typePools.Values)
                {
                    int count = pool.Queue.Count;
                    if (count > 0 && count >= threshold)
                        rows.Add((pool.Queue.Peek().GetType(), count, pool.MinCount));
                }
            }
        }
#endif
    }
}
