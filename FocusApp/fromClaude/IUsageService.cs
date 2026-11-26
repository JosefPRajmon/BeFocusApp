using FocusApp.Models;

namespace FocusApp.Services;

public interface IUsageService
{
    bool HasUsagePermission();
    bool IsAccessibilityEnabled();
    void OpenUsageSettings();
    void OpenAccessibilitySettings();
    List<AppUsage> GetTodayUsage();
    TimeSpan GetRemaining();
}
