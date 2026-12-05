namespace FocusApp.Services;

/// <summary>A foreground change of an app: resumed (came to the foreground) or paused (left it).</summary>
public readonly record struct UsageEvent(string Package, bool Resumed, long TimeStamp);

/// <summary>
/// Turns a chronological stream of resume/pause events into foreground time per app.
/// Platform-independent; the Android <c>UsageService</c> feeds it with <c>UsageEvents</c>.
/// </summary>
public static class UsageCalculator
{
    /// <summary>
    /// Sums the intervals between each resume and the following pause of the same package.
    /// Apps still resumed at the end are counted up to <paramref name="now"/>; the most recently
    /// resumed of them is reported as <c>Foreground</c> (<c>null</c> if none is open).
    /// A pause without a preceding resume (the app was opened before the queried range) is ignored.
    /// </summary>
    /// <param name="events">Events in chronological order.</param>
    /// <param name="now">End of the measured range, in the same unit as the timestamps (ms).</param>
    public static (Dictionary<string, long> Totals, string? Foreground) Compute(IEnumerable<UsageEvent> events, long now)
    {
        var totals = new Dictionary<string, long>();
        var resumedAt = new Dictionary<string, long>();

        foreach (var e in events)
        {
            if (e.Resumed)
                resumedAt[e.Package] = e.TimeStamp;
            else if (resumedAt.Remove(e.Package, out var start))
                totals[e.Package] = totals.GetValueOrDefault(e.Package) + (e.TimeStamp - start);
        }

        // Apps that are still resumed; the most recently resumed one is in the foreground
        string? foreground = resumedAt.Count > 0 ? resumedAt.MaxBy(kv => kv.Value).Key : null;

        foreach (var (pkg, start) in resumedAt)
            totals[pkg] = totals.GetValueOrDefault(pkg) + (now - start);

        return (totals, foreground);
    }
}
