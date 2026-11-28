using System.Text.Json;
using FocusApp.Models;

namespace FocusApp.Services;

// Uživatelova výslovná volba u aplikace: omezit / neomezit.
// Aplikace bez volby se řídí výchozím nastavením (hry a sociální sítě jsou omezené).
public static class AppPolicy
{
    const string Key = "exempt_packages";

    static HashSet<string> Load() =>
        Preferences.Get(Key, "").Split('|', StringSplitOptions.RemoveEmptyEntries).ToHashSet();

    public static bool IsExempt(string pkg) => Load().Contains(pkg);

    public static void SetExempt(string pkg, bool exempt)
    {
        var set = Load();
        if (exempt) set.Add(pkg); else set.Remove(pkg);
        Preferences.Set(Key, string.Join('|', set));
    }
    static Dictionary<string, bool>? _cache;

    static Dictionary<string, bool> All()
    {
        if (_cache != null) return _cache;
        var json = Preferences.Get(Key, "");
        try { _cache = string.IsNullOrEmpty(json) ? new() : JsonSerializer.Deserialize<Dictionary<string, bool>>(json) ?? new(); }
        catch { _cache = new(); }
        return _cache;
    }

    static void Save() => Preferences.Set(Key, JsonSerializer.Serialize(All()));

    // null = uživatel nic nevolil
    public static bool? GetExplicit(string pkg) => All().TryGetValue(pkg, out var v) ? v : null;

    public static void SetLimited(string pkg, bool limited)
    {
        All()[pkg] = limited;
        Save();
    }

    public static void SetLimited(IEnumerable<string> pkgs, bool limited)
    {
        foreach (var p in pkgs) All()[p] = limited;
        Save();
    }

    // Skutečný stav: volba uživatele, jinak výchozí podle kategorie
    public static bool IsLimited(AppUsage app) => GetExplicit(app.Package) ?? app.DefaultLimited;
}
