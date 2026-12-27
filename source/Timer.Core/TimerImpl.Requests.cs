using System;
using System.Collections.Generic;

namespace Timer
{
    public sealed partial class TimerImpl
    {
        private enum Kind : byte { Timeout, Interval, Frame, End, Cancel, Clear }

        // 直接存放委托和参数。提交请求不创建闭包或单独的命令对象。
        private struct Request
        {
            public Action Action;
            public uint Id;
            public float Seconds;
            public Kind Kind;
        }

        private readonly int ownerThread = Environment.CurrentManagedThreadId;
        private readonly object requestLock = new object();
        private List<Request> incoming;
        private List<Request> batch;
        private volatile bool hasRequests;

        internal bool IsOwner => Environment.CurrentManagedThreadId == ownerThread;

        private bool Enqueue(in Request request)
        {
            lock (requestLock)
            {
                if (disposed)
                    return false;

                incoming.Add(request);
                hasRequests = true;
                return true;
            }
        }

        // 锁内只交换缓冲区。锁外合并任务，遍历期间到达的请求等待下一次信号。
        private void DrainRequests()
        {
            if (!hasRequests)
                return;

            lock (requestLock)
            {
                var empty = batch;
                batch = incoming;
                incoming = empty;
                hasRequests = false;
            }

            for (int i = 0; i < batch.Count; i++)
            {
                var request = batch[i];
                switch (request.Kind)
                {
                    case Kind.Clear:
                        ClearActive();
                        break;
                    case Kind.Cancel:
                        Cancel(request.Id);
                        break;
                    default:
                        if (request.Action != null)
                            Register(request);
                        break;
                }
            }
            batch.Clear();
        }

        // 主线程取消尚未合并的 ID 时，原地去掉委托，保持其余请求的顺序。
        private void CancelPending(uint id)
        {
            if (!hasRequests)
                return;
            lock (requestLock)
            {
                for (int i = 0; i < incoming.Count; i++)
                {
                    if (incoming[i].Id == id && incoming[i].Action != null)
                    {
                        incoming[i] = default;
                        return;
                    }
                }
            }
        }

        private void DiscardRequests()
        {
            lock (requestLock)
            {
                incoming.Clear();
                hasRequests = false;
            }
            batch.Clear();
        }
    }
}
