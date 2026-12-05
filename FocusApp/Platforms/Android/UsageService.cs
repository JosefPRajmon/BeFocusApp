using Android.App;
using Android.App.Usage;
using Android.Content;
using Android.Content.PM;
using Android.Graphics;
using Android.OS;
using Android.Provider;
using Android.Telecom;
using Android.Views.InputMethods;
using FocusApp.Interface;
using FocusApp.Localization;
using FocusApp.Models;
using FocusApp.Services;

namespace FocusApp.Platforms.Android;

/// <summary>
/// Android implementation of <see cref="IUsageService"/>. Its static members are also used by
/// <see cref="BlockerService"/> and <see cref="StatusNotifier"/>, which run outside of MAUI DI.
/// </summary>
public class UsageService : IUsageService
{
    static Context Ctx => global::Android.App.Application.Context;

    // ---------- Permissions ----------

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

    public bool IsAccessibilityEnabled()
    {
        var enabled = Settings.Secure.GetString(Ctx.ContentResolver, Settings.Secure.EnabledAccessibilityServices);
        return enabled != null
            && enabled.Contains(Ctx.PackageName!, StringComparison.OrdinalIgnoreCase)
            && enabled.Contains("BlockerService", StringComparison.OrdinalIgnoreCase);
    }

    // ---------- What is never blocked ----------

    static HashSet<string>? _system;   // everything that is always exempt
    static HashSet<string>? _overlays; // system UI and keyboards: their events are ignored
    static DateTime _cachedAt;

    /// <summary>Rebuilds the exempt sets (launcher, dialer, SMS, keyboards...) at most every 5 minutes.</summary>
    static void RefreshSystemSets()
    {
        if (_system != null && DateTime.UtcNow - _cachedAt < TimeSpan.FromMinutes(5)) return;

        var pm = Ctx.PackageManager!;
        var overlays = new HashSet<string> { "com.android.systemui" };
        var system = new HashSet<string>
        {
            Ctx.PackageName!,
            "com.android.settings",
            "com.android.permissioncontroller", "com.google.android.permissioncontroller",
            "com.android.packageinstaller", "com.google.android.packageinstaller",
            "com.android.phone", "com.android.server.telecom", "com.android.emergency",
            "com.samsung.android.incallui"
        };

        try
        {
            // Launcher (home screen)
            var home = new Intent(Intent.ActionMain).AddCategory(Intent.CategoryHome);
            var homePkg = pm.ResolveActivity(home, PackageInfoFlags.MatchDefaultOnly)?.ActivityInfo?.PackageName;
            if (homePkg != null) system.Add(homePkg);

            // Phone and SMS
            var dialer = ((TelecomManager?)Ctx.GetSystemService(Context.TelecomService))?.DefaultDialerPackage;
            if (dialer != null) system.Add(dialer);
            var sms = Telephony.Sms.GetDefaultSmsPackage(Ctx);
            if (sms != null) system.Add(sms);

            // Keyboards
            var imm = (InputMethodManager?)Ctx.GetSystemService(Context.InputMethodService);
            if (imm?.EnabledInputMethodList != null)
                foreach (var im in imm.EnabledInputMethodList)
                    if (im.PackageName != null) overlays.Add(im.PackageName);
        }
        catch (Exception ex)
        {
            global::Android.Util.Log.Warn("Focus", $"SystemExempt: {ex.Message}");
        }

        system.UnionWith(overlays);
        _system = system;
        _overlays = overlays;
        _cachedAt = DateTime.UtcNow;
    }

    /// <summary>System UI or a keyboard: not an app the user opened.</summary>
    public static bool IsOverlay(string pkg) { RefreshSystemSets(); return _overlays!.Contains(pkg); }

    /// <summary>Never limited or listed: this app, settings, launcher, phone, SMS, keyboards...</summary>
    public static bool IsSystemExempt(string pkg) { RefreshSystemSets(); return _system!.Contains(pkg); }

    static bool IsLaunchable(string pkg) =>
        Ctx.PackageManager!.GetLaunchIntentForPackage(pkg) != null;

    /// <summary>
    /// Limited = a launchable, non-system app that the user limited (or that is limited by its category default).
    /// </summary>
    public static bool IsLimited(string pkg) =>
        IsLaunchable(pkg) && !IsSystemExempt(pkg) && AppPolicy.IsLimited(pkg, DefaultLimitedFor(pkg));

    public bool IsLocked() => SetupState.IsComplete && GetRemaining() <= TimeSpan.Zero;

    // ---------- Time and app list ----------

    public TimeSpan GetRemaining() => RuleEngine.Remaining(ComputeTotals(), IsLimited);

    public List<AppUsage> GetTodayUsage()
    {
        var totals = ComputeTotals();
        var pm = Ctx.PackageManager!;

        var launcher = new Intent(Intent.ActionMain).AddCategory(Intent.CategoryLauncher);
        var result = new List<AppUsage>();
        var overrides = GroupStore.LoadAll();

        foreach (var ri in pm.QueryIntentActivities(launcher, PackageInfoFlags.MatchAll))
        {
            var pkg = ri.ActivityInfo?.PackageName;
            if (pkg == null || IsSystemExempt(pkg)) continue; // launcher, phone, SMS and settings are not listed

            var categoryKey = CategoryKey(ri.ActivityInfo?.ApplicationInfo);
            var category = Strings.Get(categoryKey);
            var defaultLimited = IsDefaultLimited(categoryKey);
            DefaultCache[pkg] = defaultLimited;

            result.Add(new AppUsage
            {
                Package = pkg,
                Name = ri.LoadLabel(pm)?.ToString() ?? pkg,
                Time = TimeSpan.FromMilliseconds(totals.GetValueOrDefault(pkg)),
                DefaultLimited = defaultLimited,
                Limited = AppPolicy.IsLimited(pkg, defaultLimited),
                Category = category,
                Group = overrides.GetValueOrDefault(pkg) ?? category,
                IconBytes = LoadIcon(pm, pkg)
            });
        }

        return result.DistinctBy(a => a.Package).OrderByDescending(a => a.Time).ThenBy(a => a.Name).ToList();
    }

    static readonly Dictionary<string, byte[]?> IconCache = new();

    /// <summary>Renders the app icon into a bitmap (adaptive icons are not BitmapDrawable) and returns PNG bytes. Cached.</summary>
    static byte[]? LoadIcon(PackageManager pm, string pkg)
    {
        if (IconCache.TryGetValue(pkg, out var cached)) return cached;

        byte[]? bytes = null;
        try
        {
            const int size = 96;
            var drawable = pm.GetApplicationIcon(pkg);
            using var bmp = Bitmap.CreateBitmap(size, size, Bitmap.Config.Argb8888!)!;
            using var canvas = new Canvas(bmp);
            drawable.SetBounds(0, 0, size, size);
            drawable.Draw(canvas);

            using var ms = new MemoryStream();
            bmp.Compress(Bitmap.CompressFormat.Png!, 100, ms);
            bytes = ms.ToArray();
        }
        catch (Exception ex)
        {
            global::Android.Util.Log.Warn("Focus", $"Icon {pkg}: {ex.Message}");
        }

        IconCache[pkg] = bytes;
        return bytes;
    }

    /// <summary>
    /// Resource key of the app's category. The category is declared by the app author in the manifest;
    /// many apps (e.g. banks) have none and end up in "Other".
    /// </summary>
    static string CategoryKey(ApplicationInfo? ai)
    {
        if (ai == null) return "CatOther";
        if ((ai.Flags & (ApplicationInfoFlags)0x02000000) != 0) return "CatGames"; // FLAG_IS_GAME
        if (!OperatingSystem.IsAndroidVersionAtLeast(26)) return "CatOther";

        // Values of ApplicationInfo.CATEGORY_*
        return (int)ai.Category switch
        {
            0 => "CatGames",
            1 => "CatAudio",
            2 => "CatVideo",
            3 => "CatImage",
            4 => "CatSocial",
            5 => "CatNews",
            6 => "CatMaps",
            7 => "CatProductivity",
            _ => "CatOther"   // -1 = undefined, 8 = accessibility
        };
    }

    /// <summary>By default only games and social apps are limited.</summary>
    static bool IsDefaultLimited(string categoryKey) => categoryKey is "CatGames" or "CatSocial";

    static readonly Dictionary<string, bool> DefaultCache = new();

    /// <summary>Category default for a package, cached (filled by <see cref="GetTodayUsage"/> or looked up on demand).</summary>
    static bool DefaultLimitedFor(string pkg)
    {
        if (DefaultCache.TryGetValue(pkg, out var cached)) return cached;

        var result = false;
        try
        {
            var ai = Ctx.PackageManager!.GetApplicationInfo(pkg, PackageInfoFlags.MetaData);
            result = IsDefaultLimited(CategoryKey(ai));
        }
        catch (Exception ex)
        {
            global::Android.Util.Log.Warn("Focus", $"DefaultLimited {pkg}: {ex.Message}");
        }

        DefaultCache[pkg] = result;
        return result;
    }

    /// <summary>Today's foreground time per package in milliseconds.</summary>
    public static Dictionary<string, long> ComputeTotals() => ComputeState().Totals;

    /// <summary>
    /// Replays today's usage events. <c>Totals</c> = foreground time per package in ms;
    /// <c>Foreground</c> = the app currently in the foreground (<c>null</c> e.g. while the screen is off).
    /// </summary>
    public static (Dictionary<string, long> Totals, string? Foreground) ComputeState()
    {
        var totals = new Dictionary<string, long>();
        var usm = (UsageStatsManager)Ctx.GetSystemService(Context.UsageStatsService)!;

        var now = DateTimeOffset.Now.ToUnixTimeMilliseconds();
        var start = new DateTimeOffset(DateTime.Today).ToUnixTimeMilliseconds();

        var events = usm.QueryEvents(start, now);
        if (events == null) return (totals, null);

        var ev = new UsageEvents.Event();
        var resumedAt = new Dictionary<string, long>();

        while (events.HasNextEvent)
        {
            events.GetNextEvent(ev);
            var pkg = ev.PackageName;
            if (pkg == null) continue;

            if (ev.EventType == UsageEventType.ActivityResumed)
                resumedAt[pkg] = ev.TimeStamp;
            else if (ev.EventType == UsageEventType.ActivityPaused && resumedAt.Remove(pkg, out var s))
                totals[pkg] = totals.GetValueOrDefault(pkg) + (ev.TimeStamp - s);
        }

        // Apps that are still resumed; the most recently resumed one is in the foreground
        string? foreground = resumedAt.Count > 0 ? resumedAt.MaxBy(kv => kv.Value).Key : null;

        foreach (var (pkg, s) in resumedAt)
            totals[pkg] = totals.GetValueOrDefault(pkg) + (now - s);

        return (totals, foreground);
    }
}
