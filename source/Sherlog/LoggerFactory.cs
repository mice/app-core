using System;
using System.Collections.Concurrent;

namespace Sherlog
{
    public class LoggerFactory : ILoggerFactory
    {
        readonly ConcurrentDictionary<string, Logger> _loggers = new();
        readonly ConcurrentDictionary<string, LogLevel> _moduleLevels = new();
        readonly object _gate = new();

        volatile LogLevel _globalLogLevel;
        LogDelegate _appenders;

        public LogLevel GlobalLogLevel
        {
            get => _globalLogLevel;
            set
            {
                lock (_gate)
                {
                    _globalLogLevel = value;
                    foreach (var logger in _loggers.Values)
                    {
                        if (!_moduleLevels.ContainsKey(logger.Name))
                            logger.LogLevel = value;
                    }
                }
            }
        }

        public void SetModuleLevel(string module, bool overrideLevel, LogLevel level = LogLevel.Info)
        {
            if (string.IsNullOrEmpty(module)) return;
            lock (_gate)
            {
                if (overrideLevel)
                    _moduleLevels[module] = level;
                else
                    _moduleLevels.TryRemove(module, out _);

                if (_loggers.TryGetValue(module, out var logger))
                    logger.LogLevel = overrideLevel ? level : _globalLogLevel;
            }
        }

        public bool IsLevelEnabled(LogLevel level)
        {
            return _globalLogLevel <= level;
        }

        public bool IsLevelEnabled(string channel, LogLevel level)
        {
            if (_moduleLevels.TryGetValue(channel, out var moduleLevel))
                return moduleLevel <= level;
            return _globalLogLevel <= level;
        }

        public void AddAppender(LogDelegate appender)
        {
            lock (_gate)
            {
                _appenders += appender;
                foreach (var logger in _loggers.Values)
                    logger.OnLog += appender;
            }
        }

        public void RemoveAppender(LogDelegate appender)
        {
            lock (_gate)
            {
                _appenders -= appender;
                foreach (var logger in _loggers.Values)
                    logger.OnLog -= appender;
            }
        }

        public ILogger GetLogger(Type type) => GetLogger(type.FullName);

        public ILogger GetLogger(string name)
        {
            if (_loggers.TryGetValue(name, out var logger))
                return logger;

            // Publish under the same lock as appender changes so neither side misses the other.
            lock (_gate)
            {
                if (_loggers.TryGetValue(name, out logger))
                    return logger;

                var level = _moduleLevels.TryGetValue(name, out var moduleLevel)
                    ? moduleLevel
                    : _globalLogLevel;
                logger = new Logger(name) { LogLevel = level };
                logger.OnLog += _appenders;
                _loggers[name] = logger;
                return logger;
            }
        }

        public void ClearLoggers()
        {
            lock (_gate)
                _loggers.Clear();
        }

        public void ClearAppenders()
        {
            lock (_gate)
            {
                _appenders = null;
                foreach (var logger in _loggers.Values)
                    logger.Reset();
            }
        }
    }
}
