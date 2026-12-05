using FocusApp.Models;
using FocusApp.Services;

namespace FocusApp.Tests.TestSupport;

/// <summary>Helpers for setting up rules and usage data in tests.</summary>
public static class RuleBuilder
{
    public static Rule Rule(string pkg, int trigger, int reward, string? name = null) => new()
    {
        TriggerPackage = pkg,
        TriggerName = name ?? pkg,
        TriggerMinutes = trigger,
        RewardMinutes = reward
    };

    /// <summary>Replaces all stored rules.</summary>
    public static void Store(params Rule[] rules) => RuleStore.Save(rules.ToList());

    /// <summary>Usage totals in milliseconds from (package, minutes) pairs.</summary>
    public static Dictionary<string, long> Minutes(params (string Pkg, double Minutes)[] usage) =>
        usage.ToDictionary(u => u.Pkg, u => (long)(u.Minutes * 60_000));
}
