namespace FocusApp.Services;

// Čistá logika bez Androidu: z dnešních časů (ms na balíček) spočítá, kolik minut zbývá.
public static class RuleEngine
{
    public static int EarnedMinutes(IReadOnlyDictionary<string, long> totalsMs)
    {
        var earned = RuleStore.BaseMinutes;
        foreach (var r in RuleStore.Load())
            if (totalsMs.GetValueOrDefault(r.TriggerPackage) >= r.TriggerMinutes * 60_000L)
                earned += r.RewardMinutes;
        return earned;
    }

    // isLimited rozhoduje platforma (výjimky, systémové aplikace...)
    public static TimeSpan Remaining(IReadOnlyDictionary<string, long> totalsMs, Func<string, bool> isLimited)
    {
        // Trénovací aplikace se do spotřeby nepočítají
        var triggers = RuleStore.Load().Select(r => r.TriggerPackage).ToHashSet();
        var usedMs = totalsMs
            .Where(kv => !triggers.Contains(kv.Key) && isLimited(kv.Key))
            .Sum(kv => kv.Value);

        return TimeSpan.FromMinutes(EarnedMinutes(totalsMs)) - TimeSpan.FromMilliseconds(usedMs);
    }
}