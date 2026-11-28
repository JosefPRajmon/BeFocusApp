using System.Text.Json;

namespace FocusApp.Services;

// Vlastní zařazení aplikací do skupin (balíček -> název skupiny).
// Aplikace bez zápisu zůstávají v automatické skupině podle kategorie z Androidu.
public static class GroupStore
{
    const string Key = "group_overrides_json";

    public static Dictionary<string, string> LoadAll()
    {
        var json = Preferences.Get(Key, "");
        if (string.IsNullOrEmpty(json)) return new();
        try { return JsonSerializer.Deserialize<Dictionary<string, string>>(json) ?? new(); }
        catch { return new(); }
    }

    // group == null: vrátit na automatickou skupinu
    public static void SetOverride(string pkg, string? group)
    {
        var all = LoadAll();
        if (string.IsNullOrWhiteSpace(group)) all.Remove(pkg); else all[pkg] = group.Trim();
        Preferences.Set(Key, JsonSerializer.Serialize(all));
    }
}
