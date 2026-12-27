using System.Runtime.CompilerServices;

namespace XLogger
{
    public sealed class SimpleLogger : ILogger
    {
        public string Module { get; }

        public SimpleLogger(string module)
        {
            Module = module ?? string.Empty;
        }

        public bool IsEnabled(LogType logType)
        {
#if !LOG_ENABLED
            // The conditional CLog calls below are omitted, so don't rent a buffer for them.
            if (logType != LogType.Fatal) return false;
#endif
            return CLog.IsEnabled(Module, logType);
        }

        public void Log(string message)
        {
            CLog.Log(Module, message);
        }

        public void LogWarning(string message)
        {
            CLog.LogWarning(Module, message);
        }

        public void LogError(string message)
        {
            CLog.LogError(Module, message);
        }

        public void LogFatal(string message)
        {
            CLog.LogFatal(Module, message);
        }

        public void Log([InterpolatedStringHandlerArgument("")] ref global::Sherlog.InfoInterpolatedStringHandler handler)
        {
            CLog.Log(Module, ref handler);
        }

        public void LogWarning([InterpolatedStringHandlerArgument("")] ref global::Sherlog.WarningInterpolatedStringHandler handler)
        {
            CLog.LogWarning(Module, ref handler);
        }

        public void LogError([InterpolatedStringHandlerArgument("")] ref global::Sherlog.ErrorInterpolatedStringHandler handler)
        {
            CLog.LogError(Module, ref handler);
        }

        public void LogFatal([InterpolatedStringHandlerArgument("")] ref global::Sherlog.FatalInterpolatedStringHandler handler)
        {
            CLog.LogFatal(Module, ref handler);
        }

    }
}
