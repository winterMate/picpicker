namespace PicPicker.Tests.Support;

/// <summary>A clock that always shows the same moment.</summary>
internal sealed class FixedClock(DateTimeOffset now) : TimeProvider
{
    public static FixedClock Default { get; } = new(new DateTimeOffset(2026, 12, 13, 10, 15, 0, TimeSpan.Zero));

    public override DateTimeOffset GetUtcNow() => now;
}
