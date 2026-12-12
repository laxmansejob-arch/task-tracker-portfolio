namespace TaskTracker.UnitTests;

/// <summary>A TimeProvider frozen at a known instant so date logic is deterministic.</summary>
public sealed class FixedClock(DateTimeOffset now) : TimeProvider
{
    public static readonly DateTimeOffset Default = new(2026, 3, 15, 12, 0, 0, TimeSpan.Zero);
    public FixedClock() : this(Default) { }
    public override DateTimeOffset GetUtcNow() => now;
}
