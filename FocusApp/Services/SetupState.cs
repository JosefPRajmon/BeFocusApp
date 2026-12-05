namespace FocusApp.Services;

/// <summary>
/// First-run setup flag. Until the user finishes setup (the "Save and start" button),
/// nothing is blocked and settings are never locked.
/// </summary>
public static class SetupState
{
    const string Key = "setup_complete";

    /// <summary><c>true</c> once the user has finished the first-run setup.</summary>
    public static bool IsComplete => Preferences.Get(Key, false);

    /// <summary>Marks the setup as finished; from now on blocking and locking are active.</summary>
    public static void Complete() => Preferences.Set(Key, true);
}
