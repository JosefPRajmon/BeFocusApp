namespace FocusApp.Services;

/// <summary>A foreground change of an app: resumed (came to the foreground) or paused (left it).</summary>
public readonly record struct UsageEvent(string Package, bool Resumed, long TimeStamp);

/// <summary>Result of <see cref="UsageCalculator.Compute"/>.</summary>
/// <param name="Totals">Counted time per package (ms).</param>
/// <param name="Foreground">The app on top at the end of the range, or <c>null</c> when no app is resumed.</param>
/// <param name="ConflictSince">
/// Since when a limited app and a training app have been open at the same time (without a break),
/// or <c>null</c> when they are not open together at the end of the range.
/// </param>
public sealed record UsageState(Dictionary<string, long> Totals, string? Foreground, long? ConflictSince)
{
    /// <summary>Lets callers that do not care about conflicts write <c>var (totals, foreground) = ...</c>.</summary>
    public void Deconstruct(out Dictionary<string, long> totals, out string? foreground)
    {
        totals = Totals;
        foreground = Foreground;
    }
}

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
    /// <b>Conflict:</b> while a limited app and a training app are open at the same time, the training
    /// app earns nothing (the user could be watching the limited app next to it). The limited app is
    /// still charged when it is the one on top. <see cref="UsageState.ConflictSince"/> tells the
    /// blocker how long the conflict has lasted.
    /// </para>
    /// <para>
    /// A pause without a preceding resume (the app was opened before the queried range) is ignored.
    /// Time after the last event is counted up to <paramref name="now"/>.
    /// </para>
    /// </summary>
    /// <param name="events">Events in chronological order.</param>
    /// <param name="now">End of the measured range, in the same unit as the timestamps (ms).</param>
    /// <param name="isLimited">Whether a package is limited. <c>null</c> = no app is limited (no conflicts).</param>
    /// <param name="isTraining">Whether a package is a training app. <c>null</c> = none is.</param>
    public static UsageState Compute(
        IEnumerable<UsageEvent> events,
        long now,
        Func<string, bool>? isLimited = null,
        Func<string, bool>? isTraining = null)
    {
        // The callbacks may be slow on Android (package manager), so each package is asked once
        var trainingCache = new Dictionary<string, bool>();
        var limitedCache = new Dictionary<string, bool>();
        bool Training(string pkg) => Cached(trainingCache, pkg, isTraining);
        bool Limited(string pkg) => !Training(pkg) && Cached(limitedCache, pkg, isLimited);

        var totals = new Dictionary<string, long>();
        var resumedAt = new Dictionary<string, long>();   // apps currently resumed → time of their last resume
        string? top = null;                               // most recently resumed open app
        string? current = null;                           // app accruing time since `since`
        long? conflictSince = null;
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

            top = resumedAt.Count > 0 ? resumedAt.MaxBy(kv => kv.Value).Key : null;

            var conflict = resumedAt.Keys.Any(Limited) && resumedAt.Keys.Any(Training);
            if (!conflict) conflictSince = null;
            else conflictSince ??= e.TimeStamp;

            current = conflict && top != null && Training(top) ? null : top;
            since = e.TimeStamp;
        }

        Accrue(now);
        return new UsageState(totals, top, conflictSince);
    }

    static bool Cached(Dictionary<string, bool> cache, string pkg, Func<string, bool>? test)
    {
        if (test == null) return false;
        if (!cache.TryGetValue(pkg, out var value)) cache[pkg] = value = test(pkg);
        return value;
    }
}
