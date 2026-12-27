using System.Runtime.CompilerServices;

namespace Sherlog
{

    public partial class Logger : ILogger
    {
#nullable enable annotations
        public event LogDelegate? OnLog;
#nullable restore annotations

        public string Name { get; }

        public LogLevel LogLevel { get; internal set; }

        public Logger(string name) => Name = name;

        public void Trace(string message) => Log(LogLevel.Trace, message);
        public void Debug(string message) => Log(LogLevel.Debug, message);
        public void Info (string message) => Log(LogLevel.Info, message);
        public void Warn (string message) => Log(LogLevel.Warn, message);
        public void Error(string message) => Log(LogLevel.Error, message);
        public void Fatal(string message) => Log(LogLevel.Fatal, message);

        public void Trace([InterpolatedStringHandlerArgument("")] ref TraceStringHandler handler)
        {
            if (handler.IsEnabled) Log(LogLevel.Trace, handler.GetFormattedText());
        }

        public void Debug([InterpolatedStringHandlerArgument("")] ref DebugStringHandler handler)
        {
            if (handler.IsEnabled) Log(LogLevel.Debug, handler.GetFormattedText());
        }

        public void Info([InterpolatedStringHandlerArgument("")] ref LoggerStringHandler handler)
        {
            if (handler.IsEnabled) Log(LogLevel.Info, handler.GetFormattedText());
        }

        public void Warn([InterpolatedStringHandlerArgument("")] ref WarnStringHandler handler)
        {
            if (handler.IsEnabled) Log(LogLevel.Warn, handler.GetFormattedText());
        }

        public void Error([InterpolatedStringHandlerArgument("")] ref ErrorStringHandler handler)
        {
            if (handler.IsEnabled) Log(LogLevel.Error, handler.GetFormattedText());
        }

        public void Fatal([InterpolatedStringHandlerArgument("")] ref FatalStringHandler handler)
        {
            if (handler.IsEnabled) Log(LogLevel.Fatal, handler.GetFormattedText());
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        void Log(LogLevel logLvl, string message)
        {
            if (logLvl >= LogLevel)
                OnLog?.Invoke(this, logLvl, message);
        }

        public void Reset() => OnLog = null;
    }
}
