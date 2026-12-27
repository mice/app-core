using System.Runtime.CompilerServices;

namespace Sherlog
{
    [InterpolatedStringHandler]
    public ref struct TraceStringHandler
    {
        private LogMessageBuffer _buffer;
        public bool IsEnabled => _buffer.IsEnabled;

        public TraceStringHandler(int literalLength, int formattedCount, ILogger logger, out bool enabled)
        {
            enabled = logger.LogLevel <= LogLevel.Trace;
            _buffer = enabled ? new LogMessageBuffer(literalLength) : default;
        }

        public void AppendLiteral(string value) => _buffer.AppendLiteral(value);
        public void AppendFormatted<T>(T value) => _buffer.AppendFormatted(value);
        public void AppendFormatted<T>(T value, string format) => _buffer.AppendFormatted(value, format);
        public string GetFormattedText() => _buffer.GetFormattedText();
    }

    [InterpolatedStringHandler]
    public ref struct DebugStringHandler
    {
        private LogMessageBuffer _buffer;
        public bool IsEnabled => _buffer.IsEnabled;

        public DebugStringHandler(int literalLength, int formattedCount, ILogger logger, out bool enabled)
        {
            enabled = logger.LogLevel <= LogLevel.Debug;
            _buffer = enabled ? new LogMessageBuffer(literalLength) : default;
        }

        public void AppendLiteral(string value) => _buffer.AppendLiteral(value);
        public void AppendFormatted<T>(T value) => _buffer.AppendFormatted(value);
        public void AppendFormatted<T>(T value, string format) => _buffer.AppendFormatted(value, format);
        public string GetFormattedText() => _buffer.GetFormattedText();
    }

    [InterpolatedStringHandler]
    public ref struct WarnStringHandler
    {
        private LogMessageBuffer _buffer;
        public bool IsEnabled => _buffer.IsEnabled;

        public WarnStringHandler(int literalLength, int formattedCount, ILogger logger, out bool enabled)
        {
            enabled = logger.LogLevel <= LogLevel.Warn;
            _buffer = enabled ? new LogMessageBuffer(literalLength) : default;
        }

        public void AppendLiteral(string value) => _buffer.AppendLiteral(value);
        public void AppendFormatted<T>(T value) => _buffer.AppendFormatted(value);
        public void AppendFormatted<T>(T value, string format) => _buffer.AppendFormatted(value, format);
        public string GetFormattedText() => _buffer.GetFormattedText();
    }

    [InterpolatedStringHandler]
    public ref struct ErrorStringHandler
    {
        private LogMessageBuffer _buffer;
        public bool IsEnabled => _buffer.IsEnabled;

        public ErrorStringHandler(int literalLength, int formattedCount, ILogger logger, out bool enabled)
        {
            enabled = logger.LogLevel <= LogLevel.Error;
            _buffer = enabled ? new LogMessageBuffer(literalLength) : default;
        }

        public void AppendLiteral(string value) => _buffer.AppendLiteral(value);
        public void AppendFormatted<T>(T value) => _buffer.AppendFormatted(value);
        public void AppendFormatted<T>(T value, string format) => _buffer.AppendFormatted(value, format);
        public string GetFormattedText() => _buffer.GetFormattedText();
    }

    [InterpolatedStringHandler]
    public ref struct FatalStringHandler
    {
        private LogMessageBuffer _buffer;
        public bool IsEnabled => _buffer.IsEnabled;

        public FatalStringHandler(int literalLength, int formattedCount, ILogger logger, out bool enabled)
        {
            enabled = logger.LogLevel <= LogLevel.Fatal;
            _buffer = enabled ? new LogMessageBuffer(literalLength) : default;
        }

        public void AppendLiteral(string value) => _buffer.AppendLiteral(value);
        public void AppendFormatted<T>(T value) => _buffer.AppendFormatted(value);
        public void AppendFormatted<T>(T value, string format) => _buffer.AppendFormatted(value, format);
        public string GetFormattedText() => _buffer.GetFormattedText();
    }
}
