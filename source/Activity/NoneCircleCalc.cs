
public class NoneCircleCalc : ICircleCalc
{
    public CircleResetInfo data;

    public NoneCircleCalc(CircleResetInfo data)
    {
        this.data = data;
    }

    public (long, long) GetBegin2End(long timestamp, long beginTS)
    {
        return (data.start, data.start + data.duration);
    }

    public long GetNextResetTS(long timestamp, long beginTS)
    {
        return -1;
    }
   

    public uint GetState(long timeStamp, long beginTS, out ActivityTimeRange begin2End)
    {
        begin2End = new ActivityTimeRange(data.start, data.start + data.duration);
        return CircleResetExt._GetState(timeStamp, data.start, data.start + data.duration);
    }
}
