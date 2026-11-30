using System.Text.Json;
using FocusApp.Models;

namespace FocusApp.Services;

// Zatím v Preferences jako JSON. Později jde vyměnit za SQLite.
public static class RuleStore
{
    const string RulesKey = "rules_json";
    const string BaseKey = "base_minutes";
    const string OrderKey = "rule_order_json";

    public static int BaseMinutes
    {
        get => Preferences.Get(BaseKey, 30);
        set => Preferences.Set(BaseKey, value);
    }

    public static List<Rule> Load()
    {
        var json = Preferences.Get(RulesKey, "");
        if (string.IsNullOrEmpty(json)) return new();
        try { return JsonSerializer.Deserialize<List<Rule>>(json) ?? new(); }
        catch { return new(); }
    }

    public static void Save(List<Rule> rules) =>
        Preferences.Set(RulesKey, JsonSerializer.Serialize(rules));

    // ----- Pořadí trénovacích aplikací (stránka pravidel i oznámení) -----

    static List<string> LoadOrder()
    {
        var json = Preferences.Get(OrderKey, "");
        if (string.IsNullOrEmpty(json)) return new();
        try { return JsonSerializer.Deserialize<List<string>>(json) ?? new(); }
        catch { return new(); }
    }

    // Balíčky z pravidel v pořadí podle uživatele; nové aplikace se řadí na konec
    public static List<string> OrderedPackages(IEnumerable<Rule> rules)
    {
        var present = rules.Select(r => r.TriggerPackage).Distinct().ToList();
        var saved = LoadOrder().Where(p => present.Contains(p)).ToList();
        return saved.Concat(present.Where(p => !saved.Contains(p))).ToList();
    }

    // delta = -1 nahoru, +1 dolů
    public static void Move(string pkg, int delta)
    {
        var order = OrderedPackages(Load());
        var i = order.IndexOf(pkg);
        var j = i + delta;
        if (i < 0 || j < 0 || j >= order.Count) return;

        (order[i], order[j]) = (order[j], order[i]);
        Preferences.Set(OrderKey, JsonSerializer.Serialize(order));
    }
}
