public class WeekCircleCalc : ICircleCalc
{
    public CircleResetInfo data;

    public WeekCircleCalc(CircleResetInfo data)
    {
        this.data = data;
    }

    public long GetNextResetTS(long currentTS, long beginTS)
        => FixedCycle.NextOpening(data, TimeConst.SecondPerWeek, currentTS, beginTS);

    public uint GetState(long currentTS, long beginTS, out ActivityTimeRange begin2End)
        => FixedCycle.GetState(data, TimeConst.SecondPerWeek, currentTS, beginTS, out begin2End);

    public (long, long) GetBegin2End(long currentTS, long beginTS)
        => CircleResetExt.ActiveRange(this, currentTS, beginTS);
}
