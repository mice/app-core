using System;
using System.Text;

namespace Sherlog
{
    // Optional capacity negotiation for destinations that can flush or grow.
    internal interface ISizedWritable : IWritable
    {
        Span<byte> GetSpan(int sizeHint);
    }
}

namespace Sherlog.Formatters
{
    public class LogUTF8MessageFormatter : ILogFormatter
    {
        public void Format(IWritable writable, ILogger logger, LogLevel logLevel, string message)
        {
            var prefix = logLevel switch
            {
                LogLevel.Trace => "[Trace] ",
                LogLevel.Debug => "[Debug] ",
                LogLevel.Info => "[Info] ",
                LogLevel.Warn => "[Warn] ",
                LogLevel.Error => "[Error] ",
                LogLevel.Fatal => "[Fatal] ",
                _ => $"[{logLevel}] "
            };
            var name = (logger?.Name).AsSpan();
            var text = message.AsSpan();
            var utf8 = Encoding.UTF8;
            // Commit a complete line or leave the destination untouched.
            long size = utf8.GetByteCount(prefix) + 2L + utf8.GetByteCount(name) + utf8.GetByteCount(text);
            var span = writable is ISizedWritable sized
                ? sized.GetSpan(checked((int)size))
                : writable.GetSpan();
            if (size > span.Length)
            {
                writable.SetPos(0);
                return;
            }

            int written = utf8.GetBytes(prefix.AsSpan(), span);
            written += utf8.GetBytes(name, span.Slice(written));
            span[written++] = (byte)':';
            written += utf8.GetBytes(text, span.Slice(written));
            span[written++] = (byte)'\n';
            writable.SetPos(written);
        }
    }
}
