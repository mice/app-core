using System;
using System.Collections.Generic;

/// <summary>
/// 说明：
///     1）封装字节buffer以及MemoryStream、BinaryRender、BinaryWrite操作
///     2）对如上对象执行缓存管理
///     3）多线程安全
/// 
/// by wsh @ 2017-07-03
/// </summary>

public sealed class StreamBufferPool
{
    const int BUFFER_POOL_SIZE = 500;
    const int LargeBlockSize = 1024000;
    static readonly Dictionary<int, Queue<byte[]>> bufferPool = new Dictionary<int, Queue<byte[]>>();
    static int bufferCount;
    public static void ClearPool()
    {
        lock(bufferPool)
        {
            bufferPool.Clear();
            bufferCount = 0;
        }
    }

    private static int _GetNearestSize(int expectedSize)
    {
        //取最接近的块大小，按照  1K, 10K, 100K, 500K, 1M
        if (expectedSize <= 1024)
        {
            return 1024;
        }
        else if (expectedSize <= 10240)
        {
            return 10240;
        }
        else if (expectedSize <= 102400)
        {
            return 102400;
        }
        else if (expectedSize <= 512000)
        {
            return 512000;
        }

        long blocks = (expectedSize + (long)LargeBlockSize - 1) / LargeBlockSize;
        long capacity = blocks * LargeBlockSize;
        return capacity <= int.MaxValue ? (int)capacity : expectedSize;
    }
    public static byte[] GetBuffer(int expectedSize)
    {
        if (expectedSize < 0) throw new Exception("expectedSize must >= 0!");
        expectedSize = _GetNearestSize(expectedSize);
        lock (bufferPool)
        {
            if (bufferPool.TryGetValue(expectedSize, out var bufferCache) && bufferCache.Count > 0)
            {
                bufferCount--;
                return bufferCache.Dequeue();
            }
        }
        return new byte[expectedSize];
    }

    public static byte[] DeepCopy(byte[] bytes)
    {
        if (bytes == null) return null;
        if (bytes.Length == 0) return new byte[0];
        byte[] newBytes = GetBuffer(bytes.Length);
        Buffer.BlockCopy(bytes, 0, newBytes, 0, bytes.Length);
        return newBytes;
    }

    public static void RecycleBuffer(byte[] buffer)
    {
        if (buffer == null || buffer.Length == 0) return;
        lock (bufferPool)
        {
            if (bufferCount >= BUFFER_POOL_SIZE) return;
            if (!bufferPool.TryGetValue(buffer.Length, out var bufferCache))
            {
                bufferCache = new Queue<byte[]>();
                bufferPool.Add(buffer.Length, bufferCache);
            }
            Array.Clear(buffer, 0, buffer.Length);
            bufferCount++;
            bufferCache.Enqueue(buffer);
        }
    }
}
