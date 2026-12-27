namespace Common.Core.Async
{
    public enum AsyncCompletionStatus : byte
    {
        Invalid = 0,
        Succeeded = 1,
        Failed = 2,
        Canceled = 3
    }
}
