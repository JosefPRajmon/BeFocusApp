using Android.AccessibilityServices;
using Android.App;
using Android.OS;
using Android.Views.Accessibility;
using Android.Widget;
using FocusApp.Services;

namespace FocusApp.Platforms.Android;

[Service(Label = "Focus blokátor",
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
        if (string.IsNullOrEmpty(pkg) || pkg == PackageName || pkg == "com.android.systemui") return;

        _current = pkg;
        Evaluate(pkg);
    }

    void Evaluate(string pkg)
    {
        CancelPending();
        if (!AppPolicy.IsBlocked(pkg)) return;

        var remaining = RuleEngine.Remaining(UsageService.ComputeTotals());
        if (remaining <= TimeSpan.Zero)
        {
            Block();
            return;
        }

        // Aplikace je otevřená a ještě má čas: vyhodnoť znovu, až limit vyprší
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
        Toast.MakeText(this, "Limit vyčerpán. Splň pravidla pro další čas.", ToastLength.Short)?.Show();
    }

    public override void OnInterrupt() { }
}
