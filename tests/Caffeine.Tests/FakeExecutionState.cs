namespace Caffeine.Tests;

/// <summary>In-memory <see cref="IExecutionState"/> that records calls and scripts results.</summary>
internal sealed class FakeExecutionState : IExecutionState
{
    public Queue<bool> AcquireResults { get; } = new();

    public Queue<bool> ReleaseResults { get; } = new();

    public int AcquireCalls { get; private set; }

    public int ReleaseCalls { get; private set; }

    public bool Acquire()
    {
        AcquireCalls++;
        return AcquireResults.Count == 0 || AcquireResults.Dequeue();
    }

    public bool Release()
    {
        ReleaseCalls++;
        return ReleaseResults.Count == 0 || ReleaseResults.Dequeue();
    }
}
