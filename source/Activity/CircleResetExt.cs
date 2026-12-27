

public static class CircleResetExt
{
    /// <summary>
    /// 0未开始,1开始,2结束
    /// </summary>
    /// <param name="currentTS"></param>
    /// <param name="spanStart"></param>
    /// <param name="spanEnd"></param>
    /// <returns></returns>
    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
    public static uint _GetState(long currentTS, long spanStart, long spanEnd)
    {
        return currentTS < spanStart
            ? 0u :
            currentTS >= spanEnd
            ? 2u :
            1u;
    }

    internal static (long, long) ActiveRange(ICircleCalc calc, long currentTS, long beginTS)
    {
        return calc.GetState(currentTS, beginTS, out var range) == 1
            ? (range.begin, range.end)
            : (-1L, -1L);
    }
}
