namespace FocusApp.Services;

/// <summary>
/// Custom app groups chosen by the user (package name → group name).
/// Apps without an entry stay in the automatic group derived from their Android category.
/// </summary>
public static class GroupStore
{
    const string Key = "group_overrides_json";

    /// <summary>All custom assignments (package name → group name).</summary>
    public static Dictionary<string, string> LoadAll() => AppStorage.LoadJson<Dictionary<string, string>>(Key);

    /// <summary>
    /// Moves an app into a custom group. Passing <c>null</c> or a blank name returns it to its automatic group.
    /// </summary>
    public static void SetOverride(string pkg, string? group)
    {
        var all = LoadAll();
        if (string.IsNullOrWhiteSpace(group)) all.Remove(pkg); else all[pkg] = group.Trim();
        AppStorage.SaveJson(Key, all);
    }
}
