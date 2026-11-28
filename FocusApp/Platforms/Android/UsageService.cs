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

public class UsageService : IUsageService
{
    static Context Ctx => global::Android.App.Application.Context;

    // ---------- Oprávnění ----------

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

    // ---------- Co se nikdy neblokuje ----------

    static HashSet<string>? _system;   // vše, co je vždy vyňaté
    static HashSet<string>? _overlays; // systémové UI a klávesnice: události z nich ignorujeme
    static DateTime _cachedAt;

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
            // Launcher (plocha)
            var home = new Intent(Intent.ActionMain).AddCategory(Intent.CategoryHome);
            var homePkg = pm.ResolveActivity(home, PackageInfoFlags.MatchDefaultOnly)?.ActivityInfo?.PackageName;
            if (homePkg != null) system.Add(homePkg);

            // Telefon a SMS
            var dialer = ((TelecomManager?)Ctx.GetSystemService(Context.TelecomService))?.DefaultDialerPackage;
            if (dialer != null) system.Add(dialer);
            var sms = Telephony.Sms.GetDefaultSmsPackage(Ctx);
            if (sms != null) system.Add(sms);

            // Klávesnice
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

    public static bool IsOverlay(string pkg) { RefreshSystemSets(); return _overlays!.Contains(pkg); }
    public static bool IsSystemExempt(string pkg) { RefreshSystemSets(); return _system!.Contains(pkg); }

    static bool IsLaunchable(string pkg) =>
        Ctx.PackageManager!.GetLaunchIntentForPackage(pkg) != null;

    // Omezená = spustitelná, nesystémová aplikace, kterou uživatel omezil (nebo je ve výchozí kategorii)
    public static bool IsLimited(string pkg) =>
        IsLaunchable(pkg) && !IsSystemExempt(pkg) && (AppPolicy.GetExplicit(pkg) ?? DefaultLimitedFor(pkg));

    public bool IsLocked() => SetupState.IsComplete && GetRemaining() <= TimeSpan.Zero;

    // ---------- Čas a seznam ----------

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
            if (pkg == null || IsSystemExempt(pkg)) continue; // plocha, telefon, SMS, nastavení v seznamu nechceme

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
                Limited = AppPolicy.GetExplicit(pkg) ?? defaultLimited,
                Category = category,
                Group = overrides.GetValueOrDefault(pkg) ?? category,
                IconBytes = LoadIcon(pm, pkg)
            });
        }

        return result.DistinctBy(a => a.Package).OrderByDescending(a => a.Time).ThenBy(a => a.Name).ToList();
    }

    static readonly Dictionary<string, byte[]?> IconCache = new();

    // Ikonu vykreslíme do bitmapy (adaptivní ikony nejsou BitmapDrawable) a uložíme jako PNG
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

    // Kategorii si určuje autor aplikace v manifestu; hodně aplikací (třeba banky) ji nemá a spadne do "Ostatní"
    static string CategoryKey(ApplicationInfo? ai)
    {
        if (ai == null) return "CatOther";
        if ((ai.Flags & (ApplicationInfoFlags)0x02000000) != 0) return "CatGames"; // FLAG_IS_GAME
        if (!OperatingSystem.IsAndroidVersionAtLeast(26)) return "CatOther";

        // Hodnoty z ApplicationInfo.CATEGORY_*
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
            _ => "CatOther"   // -1 = bez kategorie, 8 = Přístupnost
        };
    }

    // Ve výchozím stavu se omezují jen hry a sociální sítě
    static bool IsDefaultLimited(string categoryKey) => categoryKey is "CatGames" or "CatSocial";

    static readonly Dictionary<string, bool> DefaultCache = new();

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
                resumedAt[pkg] = ev.TimeStamp;
            else if (ev.EventType == UsageEventType.ActivityPaused && resumedAt.Remove(pkg, out var s))
                totals[pkg] = totals.GetValueOrDefault(pkg) + (ev.TimeStamp - s);
        }

        foreach (var (pkg, s) in resumedAt)
            totals[pkg] = totals.GetValueOrDefault(pkg) + (now - s);

        return totals;
    }
}
