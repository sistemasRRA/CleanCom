using CleanCom.Domain.Time;

namespace CleanCom.IntegrationTests.Infrastructure;

/// <summary>
/// The API's clock in the tests: the real time unless a test moves it to another day (the end-to-end flow goes from
/// the day it schedules to the day of the visit). Whoever moves it puts it back with <see cref="Reset"/>.
/// </summary>
public sealed class TestClock : TimeProvider
{
    private TimeSpan offset;

    public override DateTimeOffset GetUtcNow() => System.GetUtcNow() + offset;

    /// <summary>Moves the clock to that day and Mexico City time; it keeps running from there.</summary>
    public void MoveTo(DateOnly day, TimeOnly time) => offset = BusinessTime.ToUtc(day, time) - System.GetUtcNow();

    /// <summary>Moves the clock forward (to wait for a new sign-in code without waiting for real).</summary>
    public void Advance(TimeSpan time) => offset += time;

    public void Reset() => offset = TimeSpan.Zero;
}
