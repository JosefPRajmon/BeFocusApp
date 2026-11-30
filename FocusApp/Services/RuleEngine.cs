using FocusApp.Models;

namespace FocusApp.Services;

// Pokrok u jedné trénovací aplikace: kolik dnes odběhla minut a které pravidlo je nejbližší (null = vše splněno)
public record AppProgress(string Package, string Name, int UsedMinutes, Rule? Next);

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

    // Pro každou trénovací aplikaci nejbližší nesplněné pravidlo; pořadí aplikací určuje uživatel (RuleStore.Move)
    public static List<AppProgress> Progress(IReadOnlyDictionary<string, long> totalsMs)
    {
        var rules = RuleStore.Load();
        var order = RuleStore.OrderedPackages(rules);

        return rules
            .GroupBy(r => r.TriggerPackage)
            .Select(g =>
            {
                var used = (int)(totalsMs.GetValueOrDefault(g.Key) / 60_000L);
                var next = g.Where(r => used < r.TriggerMinutes).OrderBy(r => r.TriggerMinutes).FirstOrDefault();
                return new AppProgress(g.Key, g.First().TriggerName, used, next);
            })
            .OrderBy(p => order.IndexOf(p.Package))
            .ToList();
    }
}
