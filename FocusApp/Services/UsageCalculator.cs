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
    /// Replays the events and gives time only to the app the user is actually using.
    /// <para>
    /// Several apps can be resumed at once (split screen, pop-up/floating or minimized windows),
    /// and an app moved to a small window often is not paused at all. To avoid counting such apps,
    /// at any moment only <b>one</b> app accrues time: the most recently resumed app that is still
    /// resumed. When it pauses, the time goes back to the previously resumed app that is still open.
    /// </para>
    /// <para>
    /// A pause without a preceding resume (the app was opened before the queried range) is ignored.
    /// Time after the last event is counted up to <paramref name="now"/>.
    /// </para>
    /// </summary>
    /// <param name="events">Events in chronological order.</param>
    /// <param name="now">End of the measured range, in the same unit as the timestamps (ms).</param>
    /// <returns>
    /// <c>Totals</c> = time per package; <c>Foreground</c> = the app in use at <paramref name="now"/>,
    /// or <c>null</c> when no app is resumed.
    /// </returns>
    public static (Dictionary<string, long> Totals, string? Foreground) Compute(IEnumerable<UsageEvent> events, long now)
    {
        var totals = new Dictionary<string, long>();
        var resumedAt = new Dictionary<string, long>();   // apps currently resumed → time of their last resume
        string? current = null;                           // app accruing time since `since`
        long since = 0;

        void Accrue(long until)
        {
            if (current != null && until > since)
                totals[current] = totals.GetValueOrDefault(current) + (until - since);
        }

        foreach (var e in events)
        {
            Accrue(e.TimeStamp);

            if (e.Resumed) resumedAt[e.Package] = e.TimeStamp;
            else resumedAt.Remove(e.Package);

            current = resumedAt.Count > 0 ? resumedAt.MaxBy(kv => kv.Value).Key : null;
            since = e.TimeStamp;
        }

        Accrue(now);
        return (totals, current);
    }
}
