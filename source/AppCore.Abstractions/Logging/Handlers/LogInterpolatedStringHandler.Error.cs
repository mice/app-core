using System.Runtime.CompilerServices;
using LogType = XLogger.LogType;

namespace Sherlog
{
    [InterpolatedStringHandler]
    public ref struct ErrorInterpolatedStringHandler
    {
        private LogMessageBuffer _buffer;
        public bool IsEnabled => _buffer.IsEnabled;

        public ErrorInterpolatedStringHandler(
            int literalLength,
            int formattedCount,
            string module,
            out bool enabled)
        {
            enabled = CLog.IsEnabled(module, LogType.Error);
            _buffer = enabled ? new LogMessageBuffer(literalLength) : default;
        }

        public ErrorInterpolatedStringHandler(
            int literalLength,
            int formattedCount,
            global::XLogger.ILogger logger,
            out bool enabled)
        {
            enabled = logger != null && logger.IsEnabled(LogType.Error);
            _buffer = enabled ? new LogMessageBuffer(literalLength) : default;
        }

        public void AppendLiteral(string value) => _buffer.AppendLiteral(value);
        public void AppendFormatted<T>(T value) => _buffer.AppendFormatted(value);
        public void AppendFormatted<T>(T value, string format) => _buffer.AppendFormatted(value, format);
        public string GetFormattedText() => _buffer.GetFormattedText() ?? string.Empty;
    }
}
