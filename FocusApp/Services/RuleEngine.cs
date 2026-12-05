using FocusApp.Models;

namespace FocusApp.Services;

/// <summary>
/// Progress of one training app: minutes used today and the nearest unmet rule
/// (<see cref="Next"/> is <c>null</c> when all of its rules are fulfilled).
/// </summary>
public record AppProgress(string Package, string Name, int UsedMinutes, Rule? Next);

/// <summary>
/// Platform-independent budget calculation. Works on today's usage per package in milliseconds:
/// <c>remaining = base budget + rewards of fulfilled rules − time in limited apps</c>.
/// </summary>
public static class RuleEngine
{
    /// <summary>Base budget plus the rewards of all rules fulfilled today, in minutes.</summary>
    public static int EarnedMinutes(IReadOnlyDictionary<string, long> totalsMs)
    {
        var earned = RuleStore.BaseMinutes;
        foreach (var r in RuleStore.Load())
            if (totalsMs.GetValueOrDefault(r.TriggerPackage) >= r.TriggerMinutes * 60_000L)
                earned += r.RewardMinutes;
        return earned;
    }

    /// <summary>
    /// Time left today. Negative when the budget is overspent.
    /// </summary>
    /// <param name="totalsMs">Today's foreground time per package in milliseconds.</param>
    /// <param name="isLimited">Platform decision whether a package counts against the budget (user choice, system apps...).</param>
    public static TimeSpan Remaining(IReadOnlyDictionary<string, long> totalsMs, Func<string, bool> isLimited)
    {
        // Training apps never count against the budget
        var triggers = RuleStore.TriggerPackages();
        var usedMs = totalsMs
            .Where(kv => !triggers.Contains(kv.Key) && isLimited(kv.Key))
            .Sum(kv => kv.Value);

        return TimeSpan.FromMinutes(EarnedMinutes(totalsMs)) - TimeSpan.FromMilliseconds(usedMs);
    }

    /// <summary>
    /// For each training app, the nearest unmet rule. Apps are in the user's order (see <see cref="RuleStore.Move"/>).
    /// </summary>
    public static List<AppProgress> Progress(IReadOnlyDictionary<string, long> totalsMs) =>
        RuleStore.LoadGrouped()
            .Select(g =>
            {
                var used = (int)(totalsMs.GetValueOrDefault(g.Key) / 60_000L);
                var next = g.FirstOrDefault(r => used < r.TriggerMinutes); // group is sorted by threshold
                return new AppProgress(g.Key, g.First().TriggerName, used, next);
            })
            .ToList();
}
