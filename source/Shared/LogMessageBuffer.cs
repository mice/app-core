using System;
using System.Buffers.Text;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace Sherlog
{
    internal struct LogMessageBuffer
    {
        private const int MaxRetainedCount = 4;
        private const int MaxRetainedCapacity = 4096;

        [ThreadStatic] private static Stack<Entry> _pool;

        private sealed class Entry
        {
            internal readonly StringBuilder Builder;
            internal int Version;

            internal Entry(int capacity) => Builder = new StringBuilder(Math.Max(64, capacity));
        }

        private readonly Entry _entry;
        private readonly int _version;
        private string _text;

        // A copied handler must never write to or return a buffer rented by another message.
        private bool IsActive => _entry != null && _entry.Version == _version;
        internal bool IsEnabled => IsActive || _text != null;

        internal LogMessageBuffer(int literalLength)
        {
            _entry = literalLength <= MaxRetainedCapacity && _pool != null && _pool.Count > 0
                ? _pool.Pop()
                : new Entry(literalLength);
            _version = _entry.Version;
            _text = null;
            _entry.Builder.EnsureCapacity(literalLength);
        }

        internal void AppendLiteral(string value)
        {
            if (IsActive)
                _entry.Builder.Append(value);
        }

        internal void AppendFormatted<T>(T value, string format = null)
        {
            if (!IsActive) return;
            try
            {
                if (format == "l" && value is bool flag)
                    _entry.Builder.Append(flag ? "true" : "false");
                else if (format == "l" && value is DateTime date)
                    AppendLowercaseRfc1123(date);
                else if (format == "l" && value is DateTimeOffset offset)
                    AppendLowercaseRfc1123(offset.UtcDateTime);
                else if (value is IFormattable formattable)
                    _entry.Builder.Append(formattable.ToString(format, CultureInfo.InvariantCulture));
                else
                    _entry.Builder.Append(value);
            }
            catch
            {
                Release();
                throw;
            }
        }

        // The legacy UTF-8 "l" specifier is not supported by DateTime.ToString.
        private void AppendLowercaseRfc1123(DateTime date)
        {
            Span<byte> ascii = stackalloc byte[29];
            if (!Utf8Formatter.TryFormat(date, ascii, out int written, 'l'))
                throw new FormatException();
            for (int i = 0; i < written; i++)
                _entry.Builder.Append((char)ascii[i]);
        }

        internal string GetFormattedText()
        {
            if (!IsActive) return _text;
            try
            {
                return _text = _entry.Builder.ToString();
            }
            finally
            {
                Release();
            }
        }

        private void Release()
        {
            unchecked { _entry.Version++; }
            if (_entry.Builder.Capacity > MaxRetainedCapacity) return;

            _pool ??= new Stack<Entry>(MaxRetainedCount);
            if (_pool.Count >= MaxRetainedCount) return;

            _entry.Builder.Clear();
            _pool.Push(_entry);
        }
    }
}
