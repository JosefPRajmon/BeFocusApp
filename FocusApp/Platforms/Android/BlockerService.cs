using Android.AccessibilityServices;
using Android.App;
using Android.OS;
using Android.Views.Accessibility;
using Android.Widget;
using FocusApp.Localization;
using FocusApp.Services;

namespace FocusApp.Platforms.Android;

[Service(Label = "@string/service_label",
         Permission = "android.permission.BIND_ACCESSIBILITY_SERVICE",
         Exported = true)]
[IntentFilter(new[] { "android.accessibilityservice.AccessibilityService" })]
[MetaData("android.accessibilityservice", Resource = "@xml/accessibility_service_config")]
public class BlockerService : AccessibilityService
{
    Handler? _handler;
    Java.Lang.IRunnable? _pending;
    string? _current;

    protected override void OnServiceConnected()
    {
        base.OnServiceConnected();
        _handler = new Handler(Looper.MainLooper!);
    }

    public override void OnAccessibilityEvent(AccessibilityEvent? e)
    {
        if (e == null || e.EventType != EventTypes.WindowStateChanged) return;

        var pkg = e.PackageName?.ToString();
        if (string.IsNullOrEmpty(pkg)) return;

        // Klávesnice a systémové UI nesmí zrušit časovač otevřené aplikace
        if (UsageService.IsOverlay(pkg)) return;

        _current = pkg;
        Evaluate(pkg);
    }

    void Evaluate(string pkg)
    {
        CancelPending();

        if (!UsageService.IsLimited(pkg)) return;
        if (RuleStore.Load().Any(r => r.TriggerPackage == pkg)) return; // trénovací aplikace

        var remaining = RuleEngine.Remaining(UsageService.ComputeTotals(), UsageService.IsLimited);
        global::Android.Util.Log.Debug("Focus", $"pkg={pkg} remaining={remaining}");

        if (remaining <= TimeSpan.Zero)
        {
            Block();
            return;
        }

        _pending = new Java.Lang.Runnable(() =>
        {
            if (_current == pkg) Evaluate(pkg);
        });
        _handler?.PostDelayed(_pending, (long)remaining.TotalMilliseconds + 1000);
    }

    void CancelPending()
    {
        if (_pending != null) _handler?.RemoveCallbacks(_pending);
        _pending = null;
    }

    void Block()
    {
        PerformGlobalAction(GlobalAction.Home);
        Toast.MakeText(this, Strings.Get("ToastLimitReached"), ToastLength.Short)?.Show();
    }

    public override void OnInterrupt() { }
}
