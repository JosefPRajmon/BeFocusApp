using FocusApp.Models;

namespace FocusApp.Interface;

public interface IUsageService
{
    bool HasUsagePermission();
    void OpenUsageSettings();
    void OpenAccessibilitySettings();
    bool IsAccessibilityEnabled();
    List<AppUsage> GetTodayUsage();
    TimeSpan GetRemaining();
    // Nastavení je zamčené jen po dokončení úvodního nastavení a vyčerpání limitu
    bool IsLocked();
}
