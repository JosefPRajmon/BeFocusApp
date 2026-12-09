namespace FocusApp.Services;

/// <summary>
/// Optional protection against switching the blocker off: when enabled, the system Settings
/// (including all its sub-pages), app stores and the uninstall dialog are blocked while the
/// budget is used up. Off by default.
/// </summary>
public static class SettingsLock
{
    const string Key = "block_settings_when_locked";

    /// <summary>Packages that can turn the blocker off or remove this app.</summary>
    static readonly HashSet<string> Protected =
    [
        "com.android.settings",                 // Settings incl. SubSettings (accessibility, app info...)
        "com.samsung.accessibility",            // Samsung accessibility settings
        "com.android.vending",                  // Google Play (uninstall)
        "com.sec.android.app.samsungapps",      // Galaxy Store (uninstall)
        "com.android.packageinstaller",         // uninstall dialog
        "com.google.android.packageinstaller",
    ];

    /// <summary>Whether the user turned the protection on.</summary>
    public static bool Enabled
    {
        get => AppStorage.Get(Key, false);
        set => AppStorage.Set(Key, value);
    }

    /// <summary>Whether <paramref name="pkg"/> is one of the packages blocked by this protection.</summary>
    public static bool IsProtected(string pkg) => Protected.Contains(pkg);

    /// <summary>
    /// Whether <paramref name="pkg"/> must be blocked now: setup is finished, the protection is on,
    /// the package is protected and the budget is used up.
    /// </summary>
    public static bool ShouldBlock(string pkg, TimeSpan remaining) =>
        Enabled && SetupState.IsComplete && IsProtected(pkg) && remaining <= TimeSpan.Zero;
}
