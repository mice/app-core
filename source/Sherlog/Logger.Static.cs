using System;

namespace Sherlog
{
    public partial class Logger
    {
        public static readonly LoggerFactory Default = new LoggerFactory();

        public static LogLevel GlobalLogLevel
        {
            get => Default.GlobalLogLevel;
            set => Default.GlobalLogLevel = value;
        }

        public static void SetGlobalLevel(LogLevel level) => Default.GlobalLogLevel = level;

        public static bool IsLevelEnabled(LogLevel level) => Default.IsLevelEnabled(level);

        public static bool IsLevelEnabled(string channel, LogLevel level) => Default.IsLevelEnabled(channel, level);

        public static void SetModuleLevel(string module, bool overrideLevel, LogLevel level = LogLevel.Info)
            => Default.SetModuleLevel(module, overrideLevel, level);

        public static void AddAppender(LogDelegate appender) => Default.AddAppender(appender);

        public static void RemoveAppender(LogDelegate appender) => Default.RemoveAppender(appender);

        public static Logger GetLogger(Type type) => (Logger)Default.GetLogger(type);

        public static Logger GetLogger(string name) => (Logger)Default.GetLogger(name);

        public static void ClearLoggers() => Default.ClearLoggers();

        public static void ClearAppenders() => Default.ClearAppenders();
    }
}
