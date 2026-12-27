using System.Collections.Generic;

namespace Utils
{

    public static class LocalUtils
    {

        private static Dictionary<string, string> _dict = new Dictionary<string, string>();

        public static void Init(IList<string> keys,IList<string> values)
        {
            _dict.Clear();
            for (var i = keys.Count - 1; i >= 0; i--)
            {
                _dict[keys[i]] = values[i];
            }
        }

        public static string GetValue(string key)
        {
            if (_dict == null)
            {
                return key;
            }
            if (!_dict.ContainsKey(key))
            {
                return key;
            }
            var txt = _dict[key];
            return txt;
        }
        public static string GetValueEx(string key)
        {
            if (_dict == null)
            {
                return key;
            }
            if (!_dict.ContainsKey(key))
            {
                return key;
            }
            var txt = _dict[key];
            return txt.Replace(" ","");
        }

        public static string GetValue(string key, object arg0)
        {
            if (_dict == null)
            {
                return string.Empty;
            }
            if (!_dict.ContainsKey(key))
            {
                return string.Empty;
            }
            var txt = _dict[key];
            try
            {
                if (string.IsNullOrEmpty(txt))
                {
                    return key;
                }
                return string.Format(txt, arg0);
            }
            catch (System.Exception ex)
            {
                LogFormatError(1, txt, ex);
            }
            return txt;
        }

        public static string GetValue(string key, object arg0, object arg1)
        {
            if (_dict == null || !_dict.ContainsKey(key))
            {
                return string.Empty;
            }
            var txt = _dict[key];
            try
            {
                return string.Format(txt, arg0, arg1);
            }
            catch (System.Exception ex)
            {
                LogFormatError(2, txt, ex);
            }
            return txt;
        }

        public static string GetValue(string key, object arg0, object arg1, object arg2)
        {
            if (_dict == null || !_dict.ContainsKey(key))
            {
                return string.Empty;
            }
            var txt = _dict[key];
            try
            {
                return string.Format(txt, arg0, arg1, arg2);
            }
            catch (System.Exception ex)
            {
                LogFormatError(3, txt, ex);
            }
            return txt;
        }

        public static string GetValue(string key, params object[] args)
        {
            if (_dict == null || !_dict.ContainsKey(key))
            {
                return string.Empty;
            }
            var txt = _dict[key];
            if (args.Length > 0)
            {
                try
                {
                    return string.Format(txt, args);
                }
                catch (System.Exception ex)
                {
                    LogFormatError(args.Length, txt, ex);
                }
            }
            return txt;
        }

        [System.Diagnostics.Conditional("ENABLE_LOG")]
        private static void LogFormatError(int argumentCount, string text, System.Exception exception)
        {
            UnityEngine.Debug.LogError($"格式化失败，参数长度不正确.args.len={argumentCount}, text={text},ex:{exception}");
        }
    }
}
