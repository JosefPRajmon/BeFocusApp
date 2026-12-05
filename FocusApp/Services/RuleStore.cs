using FocusApp.Models;

namespace FocusApp.Services;

/// <summary>
/// Persists the reward rules, the daily base budget and the user-defined order of training apps.
/// Stored in <see cref="AppStorage"/> as JSON for now; can be swapped for SQLite later.
/// </summary>
public static class RuleStore
{
    const string RulesKey = "rules_json";
    const string BaseKey = "base_minutes";
    const string OrderKey = "rule_order_json";

    /// <summary>Daily budget for limited apps in minutes, before any rewards. Defaults to 30.</summary>
    public static int BaseMinutes
    {
        get => AppStorage.Get(BaseKey, 30);
        set => AppStorage.Set(BaseKey, value);
    }

    /// <summary>Loads all rules.</summary>
    public static List<Rule> Load() => AppStorage.LoadJson<List<Rule>>(RulesKey);

    /// <summary>Replaces all stored rules.</summary>
    public static void Save(List<Rule> rules) => AppStorage.SaveJson(RulesKey, rules);

    /// <summary>Packages of all training apps (apps that appear as a rule trigger).</summary>
    public static HashSet<string> TriggerPackages() => Load().Select(r => r.TriggerPackage).ToHashSet();

    /// <summary>
    /// Rules grouped by training app, with groups in the user's order (see <see cref="Move"/>)
    /// and rules inside a group sorted by their trigger threshold.
    /// Used by both the rules page and the status notification so they always agree.
    /// </summary>
    public static List<IGrouping<string, Rule>> LoadGrouped()
    {
        var rules = Load();
        var order = OrderedPackages(rules);
        return rules
            .OrderBy(r => r.TriggerMinutes)
            .GroupBy(r => r.TriggerPackage)
            .OrderBy(g => order.IndexOf(g.Key))
            .ToList();
    }

    // ----- Order of training apps (rules page and notification) -----

    /// <summary>Packages from <paramref name="rules"/> in the user's order; apps not yet ordered go last.</summary>
    static List<string> OrderedPackages(IEnumerable<Rule> rules)
    {
        var present = rules.Select(r => r.TriggerPackage).Distinct().ToList();
        var saved = AppStorage.LoadJson<List<string>>(OrderKey).Where(present.Contains).ToList();
        return saved.Concat(present.Where(p => !saved.Contains(p))).ToList();
    }

    /// <summary>Moves a training app one position in the order: <paramref name="delta"/> = -1 up, +1 down.</summary>
    public static void Move(string pkg, int delta)
    {
        var order = OrderedPackages(Load());
        var i = order.IndexOf(pkg);
        var j = i + delta;
        if (i < 0 || j < 0 || j >= order.Count) return;

        (order[i], order[j]) = (order[j], order[i]);
        AppStorage.SaveJson(OrderKey, order);
    }
}
