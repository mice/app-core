using System;

public interface ITimer
{
    uint SetTimeOut(Action action, float second);
    uint SetInterval(Action action, float intervalInSec);
    uint NextFrame(Action action);
    uint ClearTimer(uint timeID);
}
