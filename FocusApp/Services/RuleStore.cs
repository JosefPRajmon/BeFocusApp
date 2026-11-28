using System.Text.Json;
using FocusApp.Models;

namespace FocusApp.Services;

// Zatím v Preferences jako JSON. Později jde vyměnit za SQLite.
public static class RuleStore
{
    const string RulesKey = "rules_json";
    const string BaseKey = "base_minutes";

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
}
