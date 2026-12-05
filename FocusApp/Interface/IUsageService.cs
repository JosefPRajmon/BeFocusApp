using FocusApp.Models;

namespace FocusApp.Interface;

/// <summary>Platform abstraction over app usage data, permissions and the remaining budget.</summary>
public interface IUsageService
{
    /// <summary><c>true</c> if the app has Usage access (<c>PACKAGE_USAGE_STATS</c>).</summary>
    bool HasUsagePermission();

    /// <summary>Opens the system Usage access settings.</summary>
    void OpenUsageSettings();

    /// <summary>Opens the system Accessibility settings, where the blocker service is enabled.</summary>
    void OpenAccessibilitySettings();

    /// <summary><c>true</c> if the blocker accessibility service is enabled.</summary>
    bool IsAccessibilityEnabled();

    /// <summary>All launchable, non-system apps with today's usage, most used first.</summary>
    List<AppUsage> GetTodayUsage();

    /// <summary>Budget left today; negative when overspent.</summary>
    TimeSpan GetRemaining();

    /// <summary>Settings are locked only after the first-run setup is finished and the budget is used up.</summary>
    bool IsLocked();
}
