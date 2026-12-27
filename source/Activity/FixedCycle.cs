using System;

// Hour, day and week rules all align to the server-local unit containing the anchor.
internal static class FixedCycle
{
    private static long CycleStart(long currentTS, long beginTS, int interval, uint unit)
    {
        long anchor = interval == 1 ? currentTS : beginTS;
        var date = ActivityClock.ServerTimestampToDateTime(anchor);
        long seconds = date.TimeOfDay.Ticks / TimeSpan.TicksPerSecond;
        if (unit == TimeConst.SecondPerHour)
            seconds %= TimeConst.SecondPerHour;
        else if (unit == TimeConst.SecondPerWeek)
            seconds += ((int)date.DayOfWeek + 6) % 7 * TimeConst.SecondPerDay;

        long boundary = anchor - seconds;
        if (interval == 1) return boundary;

        // Normalize negative remainders for queries before the anchor.
        long period = (long)interval * unit;
        long elapsed = (currentTS - boundary) % period;
        if (elapsed < 0) elapsed += period;
        return currentTS - elapsed;
    }

    internal static long NextOpening(CircleResetInfo rule, uint unit, long currentTS, long beginTS)
    {
        long opening = CycleStart(currentTS, beginTS, rule.interval, unit) + rule.start;
        return currentTS < opening ? opening : opening + (long)rule.interval * unit;
    }

    internal static uint GetState(CircleResetInfo rule, uint unit, long currentTS, long beginTS,
        out ActivityTimeRange range)
    {
        long cycle = CycleStart(currentTS, beginTS, rule.interval, unit);
        long opening = cycle + rule.start;
        long end = opening + rule.duration;
        // Preserve the existing relative ranges for single-hour and single-day rules.
        range = rule.interval == 1 && unit != TimeConst.SecondPerWeek
            ? new ActivityTimeRange(rule.start, (long)rule.start + rule.duration)
            : new ActivityTimeRange(opening, end);
        return CircleResetExt._GetState(currentTS, opening, end);
    }
}
