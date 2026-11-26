namespace FocusApp.Services;

// Seznam omezovaných balíčků (Preferences = SharedPreferences, čte ho i AccessibilityService)
public static class AppPolicy
{
    const string Key = "blocked_packages";

    static HashSet<string> Load() =>
        Preferences.Get(Key, "").Split('|', StringSplitOptions.RemoveEmptyEntries).ToHashSet();

    public static IEnumerable<string> All() => Load();

    public static bool IsBlocked(string pkg) => Load().Contains(pkg);

    public static void Set(string pkg, bool blocked)
    {
        var set = Load();
        if (blocked) set.Add(pkg); else set.Remove(pkg);
        Preferences.Set(Key, string.Join('|', set));
    }
}
