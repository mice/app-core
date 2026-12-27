using System.Runtime.CompilerServices;

namespace XLogger
{
    public enum LogType
    {
        Info = 0,
        Warning = 1,
        Error = 2,
        Fatal = 3
    }

    public interface ILogger
    {
        string Module { get; }

        bool IsEnabled(LogType logType);
        void Log(string message);
        void LogWarning(string message);
        void LogError(string message);
        void LogFatal(string message);

        void Log([InterpolatedStringHandlerArgument("")] ref global::Sherlog.InfoInterpolatedStringHandler handler);

        void LogWarning([InterpolatedStringHandlerArgument("")] ref global::Sherlog.WarningInterpolatedStringHandler handler);

        void LogError([InterpolatedStringHandlerArgument("")] ref global::Sherlog.ErrorInterpolatedStringHandler handler);

        void LogFatal([InterpolatedStringHandlerArgument("")] ref global::Sherlog.FatalInterpolatedStringHandler handler);
    }
}
