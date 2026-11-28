using FocusApp.Models;

namespace FocusApp.Interface;

public interface IUsageService
{
    bool HasUsagePermission();
    bool IsAccessibilityEnabled();
    void OpenUsageSettings();
    void OpenAccessibilitySettings();
    List<AppUsage> GetTodayUsage();
    TimeSpan GetRemaining();
}
