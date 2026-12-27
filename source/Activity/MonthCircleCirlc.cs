using System;

public class MonthCirclCalc : ICircleCalc
{
    public CircleResetInfo data;

    public MonthCirclCalc(CircleResetInfo data)
    {
        this.data = data;
    }

    private long Opening(long currentTS, DateTime localNow, int monthOffset)
    {
        // Start from day one so February's clamped date never changes the configured day.
        var month = new DateTime(localNow.Year, localNow.Month, 1).AddMonths(monthOffset);
        int dayIndex = (int)(data.start / TimeConst.SecondPerDay);
        int lastIndex = DateTime.DaysInMonth(month.Year, month.Month) - 1;
        var localStart = month.AddDays(Math.Min(dayIndex, lastIndex))
            .AddSeconds(data.start % TimeConst.SecondPerDay);
        return currentTS + (localStart.Ticks - localNow.Ticks) / TimeSpan.TicksPerSecond;
    }

    public long GetNextResetTS(long currentTS, long beginTS)
    {
        var now = ActivityClock.ServerTimestampToDateTime(currentTS);
        long opening = Opening(currentTS, now, 0);
        return currentTS < opening ? opening : Opening(currentTS, now, 1);
    }

    public uint GetState(long currentTS, long beginTS, out ActivityTimeRange begin2End)
    {
        var now = ActivityClock.ServerTimestampToDateTime(currentTS);
        long opening = Opening(currentTS, now, 0);
        if (currentTS < opening)
        {
            long previous = Opening(currentTS, now, -1);
            long previousEnd = data.duration <= 0 ? opening : previous + data.duration;
            if (currentTS < previousEnd)
            {
                begin2End = new ActivityTimeRange(previous, previousEnd);
                return 1;
            }
        }

        long end = data.duration <= 0 ? Opening(currentTS, now, 1) : opening + data.duration;
        begin2End = new ActivityTimeRange(opening, end);
        return CircleResetExt._GetState(currentTS, opening, end);
    }

    public (long, long) GetBegin2End(long currentTS, long beginTS)
        => CircleResetExt.ActiveRange(this, currentTS, beginTS);
}
