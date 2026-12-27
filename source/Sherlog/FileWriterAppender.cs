using System;
using System.Buffers;
using System.IO;

namespace Sherlog.Appenders
{
    public class FileWriterAppender : ISizedWritable
    {
        private readonly object _gate = new object();
        private readonly string _filePath;
        private readonly ILogFormatter _formatter;
        private readonly byte[] _buffer = new byte[8 * 1024];
        private byte[] _oversized;
        private int _position;

        public FileWriterAppender(string filePath, ILogFormatter formatter)
        {
            _filePath = filePath;
            _formatter = formatter;
        }

        public Span<byte> GetSpan() => (_oversized ?? _buffer).AsSpan(_position);

        Span<byte> ISizedWritable.GetSpan(int sizeHint)
        {
            if (sizeHint > GetSpan().Length)
            {
                FlushBuffer();
                if (sizeHint > _buffer.Length)
                    _oversized = ArrayPool<byte>.Shared.Rent(sizeHint);
            }
            return GetSpan();
        }

        public void SetPos(int writeCount) => _position += writeCount;

        public void WriteLine(ILogger logger, LogLevel logLevel, string message)
        {
            lock (_gate)
            {
                if (_position > 6 * 1024)
                    FlushBuffer();

                _formatter.Format(this, logger, logLevel, message);
                if (_oversized != null)
                    FlushBuffer();
            }
        }

        public void Flush()
        {
            lock (_gate)
                FlushBuffer();
        }

        private void FlushBuffer()
        {
            if (_position > 0)
            {
                using (var stream = new FileStream(_filePath, FileMode.Append, FileAccess.Write))
                    stream.Write(_oversized ?? _buffer, 0, _position);
                _position = 0;
            }

            if (_oversized != null)
            {
                ArrayPool<byte>.Shared.Return(_oversized);
                _oversized = null;
            }
        }
    }
}
