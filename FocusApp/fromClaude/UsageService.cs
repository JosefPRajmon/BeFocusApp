using Android.App;
using Android.App.Usage;
using Android.Content;
using Android.Content.PM;
using Android.OS;
using Android.Provider;
using FocusApp.Models;
using FocusApp.Services;

namespace FocusApp.Platforms.Android;

public class UsageService : IUsageService
{
    static Context Ctx => global::Android.App.Application.Context;
   
    public bool HasUsagePermission()
    {
        var ops = (AppOpsManager)Ctx.GetSystemService(Context.AppOpsService)!;
        var uid = Process.MyUid();
        var pkg = Ctx.PackageName!;
        var mode = OperatingSystem.IsAndroidVersionAtLeast(29)
            ? ops.UnsafeCheckOpNoThrow(AppOpsManager.OpstrGetUsageStats, uid, pkg)
            : ops.CheckOpNoThrow(AppOpsManager.OpstrGetUsageStats, uid, pkg);
        return mode == AppOpsManagerMode.Allowed;
    }

    public void OpenUsageSettings() =>
        Ctx.StartActivity(new Intent(Settings.ActionUsageAccessSettings).AddFlags(ActivityFlags.NewTask));

    public void OpenAccessibilitySettings() =>
        Ctx.StartActivity(new Intent(Settings.ActionAccessibilitySettings).AddFlags(ActivityFlags.NewTask));

    public TimeSpan GetRemaining() => RuleEngine.Remaining(ComputeTotals());

    public List<AppUsage> GetTodayUsage()
    {
        var totals = ComputeTotals();
        var pm = Ctx.PackageManager!;

        // Všechny spustitelné aplikace (potřebuje <queries> v manifestu)
        var launcher = new Intent(Intent.ActionMain).AddCategory(Intent.CategoryLauncher);
        var result = new List<AppUsage>();

        foreach (var ri in pm.QueryIntentActivities(launcher, PackageInfoFlags.MatchAll))
        {
            var pkg = ri.ActivityInfo?.PackageName;
            if (pkg == null || pkg == Ctx.PackageName) continue;

            result.Add(new AppUsage
            {
                Package = pkg,
                Name = ri.LoadLabel(pm)?.ToString() ?? pkg,
                Time = TimeSpan.FromMilliseconds(totals.GetValueOrDefault(pkg)),
                Limited = AppPolicy.IsBlocked(pkg)
            });
        }

        return result.DistinctBy(a => a.Package).OrderByDescending(a => a.Time).ThenBy(a => a.Name).ToList();
    }
    public bool IsAccessibilityEnabled()
    {
        var enabled = Settings.Secure.GetString(Ctx.ContentResolver, Settings.Secure.EnabledAccessibilityServices);
        return enabled != null
            && enabled.Contains(Ctx.PackageName!, StringComparison.OrdinalIgnoreCase)
            && enabled.Contains("BlockerService", StringComparison.OrdinalIgnoreCase);
    }
    public static Dictionary<string, long> ComputeTotals()
    {
        var totals = new Dictionary<string, long>();
        var usm = (UsageStatsManager)Ctx.GetSystemService(Context.UsageStatsService)!;

        var now = DateTimeOffset.Now.ToUnixTimeMilliseconds();
        var start = new DateTimeOffset(DateTime.Today).ToUnixTimeMilliseconds();

        var events = usm.QueryEvents(start, now);
        if (events == null) return totals;

        var ev = new UsageEvents.Event();
        var resumedAt = new Dictionary<string, long>();

        while (events.HasNextEvent)
        {
            events.GetNextEvent(ev);
            var pkg = ev.PackageName;
            if (pkg == null) continue;

            if (ev.EventType == UsageEventType.ActivityResumed)
            {
                resumedAt[pkg] = ev.TimeStamp;
            }
            else if (ev.EventType == UsageEventType.ActivityPaused && resumedAt.Remove(pkg, out var s))
            {
                totals[pkg] = totals.GetValueOrDefault(pkg) + (ev.TimeStamp - s);
            }
        }

        // Aplikace, která je právě otevřená
        foreach (var (pkg, s) in resumedAt)
            totals[pkg] = totals.GetValueOrDefault(pkg) + (now - s);

        return totals;
    }
}
