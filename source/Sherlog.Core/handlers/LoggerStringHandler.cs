using System.Runtime.CompilerServices;

namespace Sherlog
{
    [InterpolatedStringHandler]
    public ref struct LoggerStringHandler
    {
        private LogMessageBuffer _buffer;
        public bool IsEnabled => _buffer.IsEnabled;

        public LoggerStringHandler(int literalLength, int formattedCount, ILogger logger, out bool enabled)
        {
            enabled = logger.LogLevel <= LogLevel.Info;
            _buffer = enabled ? new LogMessageBuffer(literalLength) : default;
        }

        public void AppendLiteral(string value) => _buffer.AppendLiteral(value);
        public void AppendFormatted<T>(T value) => _buffer.AppendFormatted(value);
        public void AppendFormatted<T>(T value, string format) => _buffer.AppendFormatted(value, format);
        public string GetFormattedText() => _buffer.GetFormattedText();
    }
}
