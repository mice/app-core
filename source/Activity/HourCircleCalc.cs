public class HourCircleCalc : ICircleCalc
{
    public CircleResetInfo data;

    public HourCircleCalc(CircleResetInfo data)
    {
        this.data = data;
    }

    public long GetNextResetTS(long currentTS, long beginTS)
        => FixedCycle.NextOpening(data, TimeConst.SecondPerHour, currentTS, beginTS);

    public uint GetState(long currentTS, long beginTS, out ActivityTimeRange begin2End)
        => FixedCycle.GetState(data, TimeConst.SecondPerHour, currentTS, beginTS, out begin2End);

    public (long, long) GetBegin2End(long currentTS, long beginTS)
        => CircleResetExt.ActiveRange(this, currentTS, beginTS);
}
