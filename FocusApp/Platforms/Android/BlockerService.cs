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
    Java.Lang.IRunnable? _tick;
    StatusNotifier? _notifier;
    DateTime _lastNotification = DateTime.MinValue;
    string? _current;

    protected override void OnServiceConnected()
    {
        base.OnServiceConnected();
        _handler = new Handler(Looper.MainLooper!);
        _notifier = new StatusNotifier();

        // Stálé oznámení se přepočítá každou minutu (a při práci s telefonem ještě častěji, viz OnAccessibilityEvent)
        _tick = new Java.Lang.Runnable(() =>
        {
            RefreshNotification();
            _handler?.PostDelayed(_tick, 60_000);
        });
        _handler.Post(_tick);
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

        if ((DateTime.UtcNow - _lastNotification).TotalSeconds > 15) RefreshNotification();
    }

    void Evaluate(string pkg)
    {
        CancelPending();

       // if (!SetupState.IsComplete) return; // úvodní nastavení ještě není uložené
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

    void RefreshNotification()
    {
        _lastNotification = DateTime.UtcNow;

        // Při zhasnuté obrazovce oznámení nepřepočítáváme
        var power = (PowerManager?)GetSystemService(PowerService);
        if (power is { IsInteractive: false }) return;

        try { _notifier?.Update(); }
        catch (Exception ex) { global::Android.Util.Log.Warn("Focus", $"Notification: {ex.Message}"); }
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

    public override void OnDestroy()
    {
        CancelPending();
        if (_tick != null) _handler?.RemoveCallbacks(_tick);
        _notifier?.Cancel();
        base.OnDestroy();
    }
}
