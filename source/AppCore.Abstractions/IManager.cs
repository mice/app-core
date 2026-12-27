public enum PollType
{
    Update,
    LateUpdate,
    FixedUpdate,
    Interval
}

public struct PollPolicy
{
    public PollType Type;
    public float Interval;
    public int Priority;
}


public interface IPollable
{
    PollPolicy Policy { get; }

    void Poll(float dt);
}

public interface IManager
{
    void Init();
    void Shutdown();
}