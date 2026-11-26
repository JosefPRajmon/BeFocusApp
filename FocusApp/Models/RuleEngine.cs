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

    public static TimeSpan Remaining(IReadOnlyDictionary<string, long> totalsMs)
    {
        // Trénovací aplikace se do spotřeby nepočítají, i kdyby byly omylem zamčené
        var triggers = RuleStore.Load().Select(r => r.TriggerPackage).ToHashSet();
        var usedMs = AppPolicy.All()
            .Where(p => !triggers.Contains(p))
            .Sum(p => totalsMs.GetValueOrDefault(p));

        return TimeSpan.FromMinutes(EarnedMinutes(totalsMs)) - TimeSpan.FromMilliseconds(usedMs);
    }
}
