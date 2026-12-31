using System;

// Platform independent. The Windows notification adapter decides whether a failure
// is recoverable. A new listening session always starts at the shortest delay.
internal sealed class RetrySchedule
{
    static readonly int[] Seconds = { 1, 2, 4, 8, 16, 30 };
    int failures;
    public bool IsRetrying => failures > 0;
    public TimeSpan NextDelay()
    {
        failures = Math.Min(failures + 1, Seconds.Length);
        return TimeSpan.FromSeconds(Seconds[failures - 1]);
    }
    public void Reset() => failures = 0;
}
