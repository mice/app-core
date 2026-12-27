public class DayCircleCalc : ICircleCalc
{
    public static uint SECOND_PER_DAY = TimeConst.SecondPerDay;
    public CircleResetInfo data;

    public DayCircleCalc(CircleResetInfo data)
    {
        this.data = data;
    }

    public long GetNextResetTS(long currentTS, long beginTS)
        => FixedCycle.NextOpening(data, TimeConst.SecondPerDay, currentTS, beginTS);

    public uint GetState(long currentTS, long beginTS, out ActivityTimeRange begin2End)
        => FixedCycle.GetState(data, TimeConst.SecondPerDay, currentTS, beginTS, out begin2End);

    public (long, long) GetBegin2End(long currentTS, long beginTS)
        => CircleResetExt.ActiveRange(this, currentTS, beginTS);

    public static long GetHourOfDayTS(long beginTS, int hour = 0)
    {
        var date = ActivityClock.ServerTimestampToDateTime(beginTS);
        return beginTS - (long)date.TimeOfDay.TotalSeconds + (long)hour * TimeConst.SecondPerHour;
    }
}
