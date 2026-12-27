public static class DataFactory
{

    #region Core Abstraction;
    /// <summary>
    /// 设计上,被DataFactory池化的对象,如果有托管实力引用,应该实现这个接口,在Reset方法中清理托管实力引用,以免造成内存泄漏
    /// 比如: 
    /// - 引用了UnityEngine.Object的对象
    /// - 引用了容器类的对象,比如List, Dictionary等,在Reset方法中应该调用Clear方法清理容器,以免造成内存泄漏
    /// </summary>
    public interface IResetable
    {
        void Reset();
    }

    public interface IDataFactory
    {
        T Get<T>() where T : new();
        System.Collections.Generic.List<T> GetList<T>();
        System.Collections.Generic.HashSet<T> GetHashSet<T>();
        System.Collections.Generic.Dictionary<TKey, TValue> GetDictionary<TKey, TValue>();
        void Release(object obj);
        void SetResideCount<T>(byte minResideCount, short maxCount) where T : class;
        void SetResetHandler(System.Type type, System.Action<object> resetHandler);
        void ForceClear<T>();
        void Clear();
    }

    [System.AttributeUsage(System.AttributeTargets.Field|System.AttributeTargets.Property, Inherited = false)]
    public class RefResetAttribute : System.Attribute
    {
        public bool Clear;
        public string Description;
        /// <summary>
        /// 默认清理.
        /// </summary>
        public RefResetAttribute() {
            this.Clear = true;
            this.Description = string.Empty;
        }

        /// <summary>
        /// 如果不清理,应该给出理由.
        /// </summary>
        /// <param name="description"></param>
        public RefResetAttribute(string description)
        {
            this.Clear = false;
            this.Description = description;
        }
    }
    #endregion

    class DefaultDataFactory : IDataFactory
    {
        public T Get<T>() where T : new()
        {
            return new T();
        }

        public System.Collections.Generic.List<T> GetList<T>() 
        {
            return Get<System.Collections.Generic.List<T>>();
        }

        public System.Collections.Generic.HashSet<T> GetHashSet<T>()
        {
            return Get<System.Collections.Generic.HashSet<T>>();
        }

        public System.Collections.Generic.Dictionary<TKey, TValue> GetDictionary<TKey, TValue>()
        {
            return Get<System.Collections.Generic.Dictionary<TKey, TValue>>();
        }

        public void Release(object obj)
        {

        }

        public void SetResideCount<T>(byte minResideCount, short maxCount) where T : class
        {

        }

        public void SetResetHandler(System.Type type, System.Action<object> resetHandler)
        {

        }

        public void ForceClear<T>()
        {

        }
        public void Clear()
        {

        }
    }

    private static IDataFactory Factory;
    private static IDataFactory DefaultFactory;
    static DataFactory()
    {
        DefaultFactory = new DefaultDataFactory();
        Factory = DefaultFactory;
    }

    public static void SetDataFactory(IDataFactory dataFactory)
    {
        Factory = dataFactory ?? DefaultFactory;
    }

    public static T Get<T>() where T : new()
    {
        return Factory.Get<T>();
    }

    public static System.Collections.Generic.List<T> GetList<T>()
    {
        return Factory.GetList<T>();
    }

    public static System.Collections.Generic.HashSet<T> GetHashSet<T>()
    {
        return Factory.GetHashSet<T>();
    }

    public static System.Collections.Generic.Dictionary<TKey, TValue> GetDictionary<TKey, TValue>()
    {
        return Factory.GetDictionary<TKey, TValue>();
    }

    public static void Release(object obj)
    {
        Factory.Release(obj);
    }

    public static void SetResetHandler(System.Type type, System.Action<object> resetHandler)
    {
        Factory.SetResetHandler(type, resetHandler);
    }

    public static void ForceClear<T>()
    {
        Factory.ForceClear<T>();
    }

    public static void Clear()
    {
        Factory.Clear();
    }
}
