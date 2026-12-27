

using System;
using System.Runtime.CompilerServices;

namespace Sherlog
{
    public delegate void LogDelegate(ILogger logger, LogLevel logLevel, string message);
    public enum LogLevel
    {
        Trace,
        Debug,
        Info,
        Warn,
        Error,
        Fatal
    }

    public interface ILogger
    {
        string Name { get; }
        LogLevel LogLevel { get; }

        void Trace(string message);
        void Debug(string message);
        void Info(string message);
        void Warn(string message);
        void Error(string message);
        void Fatal(string message);

        void Trace([InterpolatedStringHandlerArgument("")] ref TraceStringHandler handler);
        void Debug([InterpolatedStringHandlerArgument("")] ref DebugStringHandler handler);
        void Info([InterpolatedStringHandlerArgument("")] ref LoggerStringHandler handler);
        void Warn([InterpolatedStringHandlerArgument("")] ref WarnStringHandler handler);
        void Error([InterpolatedStringHandlerArgument("")] ref ErrorStringHandler handler);
        void Fatal([InterpolatedStringHandlerArgument("")] ref FatalStringHandler handler);
    }

    public interface ILoggerFactory
    {
        ILogger GetLogger(string name);
        ILogger GetLogger(Type type);
        LogLevel GlobalLogLevel { get; set; }
        void SetModuleLevel(string module, bool overrideLevel, LogLevel level = LogLevel.Info);
        bool IsLevelEnabled(string channel, LogLevel level);
        void AddAppender(LogDelegate appender);
        void RemoveAppender(LogDelegate appender);
        void ClearAppenders();
        void ClearLoggers();
    }

    public interface IWritable
    {
        Span<byte> GetSpan();

        void SetPos(int pos);
    }

    public interface ILogFormatter
    {
        void Format(IWritable writable, ILogger logger, LogLevel logLevel, string message);
    }
}
