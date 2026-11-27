namespace FocusApp.Services;

// Výjimky: aplikace, které se NIKDY neblokují (banka, doprava...). Všechno ostatní je omezené.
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
}