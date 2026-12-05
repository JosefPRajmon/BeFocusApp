using FocusApp.Models;

namespace FocusApp.Services;

/// <summary>
/// The user's explicit per-app choice: limited or not limited.
/// Apps without a choice fall back to the category default (games and social apps are limited).
/// </summary>
public static class AppPolicy
{
    // The key name is historical (it used to hold a list of exempt packages); kept so existing data survives.
    const string Key = "exempt_packages";

    static Dictionary<string, bool>? _cache;

    /// <summary>All explicit choices (package name → limited), loaded once and cached.</summary>
    static Dictionary<string, bool> All() => _cache ??= AppStorage.LoadJson<Dictionary<string, bool>>(Key);

    /// <summary>Drops the in-memory cache so the next read comes from storage.</summary>
    internal static void ResetCache() => _cache = null;

    static void Save() => AppStorage.SaveJson(Key, All());

    /// <summary>The user's explicit choice for a package, or <c>null</c> if the user never chose.</summary>
    public static bool? GetExplicit(string pkg) => All().TryGetValue(pkg, out var v) ? v : null;

    /// <summary>Stores an explicit choice for a single package.</summary>
    public static void SetLimited(string pkg, bool limited) => SetLimited(new[] { pkg }, limited);

    /// <summary>Stores the same explicit choice for several packages (e.g. a whole group) with a single write.</summary>
    public static void SetLimited(IEnumerable<string> pkgs, bool limited)
    {
        foreach (var p in pkgs) All()[p] = limited;
        Save();
    }

    /// <summary>Effective state: the user's choice if any, otherwise <paramref name="defaultLimited"/>.</summary>
    public static bool IsLimited(string pkg, bool defaultLimited) => GetExplicit(pkg) ?? defaultLimited;

    /// <summary>Effective state of an app from the usage list.</summary>
    public static bool IsLimited(AppUsage app) => IsLimited(app.Package, app.DefaultLimited);
}
