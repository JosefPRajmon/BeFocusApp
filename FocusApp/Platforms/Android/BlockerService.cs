using Android.AccessibilityServices;
using Android.App;
using Android.OS;
using Android.Views.Accessibility;
using Android.Widget;
using FocusApp.Localization;
using FocusApp.Services;

namespace FocusApp.Platforms.Android;

/// <summary>
/// Accessibility service that enforces the budget: when a limited app is in the foreground and the
/// budget is used up, it presses Home and shows a toast. It only listens to window-state changes
/// (which app is open) and never reads screen content.
/// </summary>
[Service(Label = "@string/service_label",
         Permission = "android.permission.BIND_ACCESSIBILITY_SERVICE",
         Exported = true)]
[IntentFilter(new[] { "android.accessibilityservice.AccessibilityService" })]
[MetaData("android.accessibilityservice", Resource = "@xml/accessibility_service_config")]
public class BlockerService : AccessibilityService
{
    const int WatchdogMs = 10_000;
    const long ConflictLimitMs = 5 * 60_000; // how long a limited and a training app may be open together

    Handler? _handler;
    Java.Lang.IRunnable? _pending;   // exact timer: fires the moment the budget runs out
    Java.Lang.IRunnable? _tick;      // watchdog: checks every 10 s while the screen is on
    StatusNotifier? _notifier;
    DateTime _lastNotification = DateTime.MinValue;
    long? _warnedConflict;                      // start of the conflict the user was last warned about
    DateTime _lastConflictWarning = DateTime.MinValue;

    protected override void OnServiceConnected()
    {
        base.OnServiceConnected();
        _handler = new Handler(Looper.MainLooper!);
        _notifier = new StatusNotifier();

        _tick = new Java.Lang.Runnable(() =>
        {
            Tick();
            _handler?.PostDelayed(_tick!, WatchdogMs);
        });
        _handler.Post(_tick);
    }

    bool IsScreenOn() => ((PowerManager?)GetSystemService(PowerService))?.IsInteractive != false;

    void Tick()
    {
        if (!IsScreenOn()) return;

        Enforce();
        if ((DateTime.UtcNow - _lastNotification).TotalSeconds >= 60) RefreshNotification();
    }

    public override void OnAccessibilityEvent(AccessibilityEvent? e)
    {
        if (e == null || e.EventType != EventTypes.WindowStateChanged) return;

        var pkg = e.PackageName?.ToString();
        if (string.IsNullOrEmpty(pkg)) return;

        // Keyboards and system UI are not apps the user opened
        if (UsageService.IsOverlay(pkg)) return;

        var state = UsageService.ComputeState();
        if (GuardSettings(pkg, state.Totals)) return;
        if (!CheckConflict(state)) Evaluate(pkg, state.Totals);

        if ((DateTime.UtcNow - _lastNotification).TotalSeconds > 15) RefreshNotification();
    }

    /// <summary>Whether <paramref name="pkg"/> may be blocked at all. Training apps are never blocked.</summary>
    static bool IsEnforceable(string pkg) =>
        SetupState.IsComplete
        && UsageService.IsLimited(pkg)
        && !RuleStore.TriggerPackages().Contains(pkg);

    /// <summary>Immediate check of the app from an accessibility event (blocks right after it opens).</summary>
    void Evaluate(string pkg, Dictionary<string, long> totals)
    {
        // A foreign window (bubble, system panel...) must not cancel the timer of the app that keeps running
        if (!IsEnforceable(pkg)) return;

        Apply(RuleEngine.Remaining(totals, UsageService.IsLimited), $"event pkg={pkg}");
    }

    /// <summary>
    /// Check based on the real foreground app (from usage events). Called by the exact timer and the watchdog.
    /// </summary>
    void Enforce()
    {
        var state = UsageService.ComputeState();
        if (CheckConflict(state)) return;

        var (totals, foreground) = state;
        if (foreground != null && GuardSettings(foreground, totals)) return;
        if (foreground == null || !IsEnforceable(foreground)) return;

        Apply(RuleEngine.Remaining(totals, UsageService.IsLimited), $"enforce fg={foreground}");
    }

    /// <summary>Blocks now if the budget is used up, otherwise schedules a re-check for when it runs out.</summary>
    void Apply(TimeSpan remaining, string logContext)
    {
        global::Android.Util.Log.Debug("Focus", $"{logContext} remaining={remaining}");

        if (remaining <= TimeSpan.Zero) Block();
        else Schedule(remaining);
    }

    void Schedule(TimeSpan remaining)
    {
        CancelPending();
        _pending = new Java.Lang.Runnable(Enforce);
        _handler?.PostDelayed(_pending, (long)remaining.TotalMilliseconds + 1000);
    }

    void RefreshNotification()
    {
        _lastNotification = DateTime.UtcNow;

        // Do not recalculate the notification while the screen is off
        if (!IsScreenOn()) return;

        try { _notifier?.Refresh(); }
        catch (Exception ex) { global::Android.Util.Log.Warn("Focus", $"Notification: {ex.Message}"); }
    }

    void CancelPending()
    {
        if (_pending != null) _handler?.RemoveCallbacks(_pending);
        _pending = null;
    }

    /// <summary>
    /// Optional protection (<see cref="SettingsLock"/>): while the budget is used up, Settings, app stores
    /// and the uninstall dialog are sent away, so the blocker cannot be switched off.
    /// </summary>
    /// <returns><c>true</c> when <paramref name="pkg"/> was blocked now.</returns>
    bool GuardSettings(string pkg, Dictionary<string, long> totals)
    {
        if (!SettingsLock.Enabled || !SettingsLock.IsProtected(pkg)) return false;
        if (!SettingsLock.ShouldBlock(pkg, RuleEngine.Remaining(totals, UsageService.IsLimited))) return false;

        global::Android.Util.Log.Debug("Focus", $"settings lock pkg={pkg}");
        Block("ToastSettingsLocked");
        return true;
    }

    /// <summary>
    /// A limited app and a training app are open at the same time (split screen, floating window):
    /// training does not count, the user is warned about once a minute, and after
    /// <see cref="ConflictLimitMs"/> both are sent away with Home.
    /// </summary>
    /// <returns><c>true</c> when the apps were closed now.</returns>
    bool CheckConflict(UsageState state)
    {
        if (state.ConflictSince is not long since || !SetupState.IsComplete) return false;

        var left = TimeSpan.FromMilliseconds(ConflictLimitMs - (DateTimeOffset.Now.ToUnixTimeMilliseconds() - since));
        global::Android.Util.Log.Debug("Focus", $"conflict since={since} left={left}");

        if (left <= TimeSpan.Zero)
        {
            Block("ToastConflictClosed");
            return true;
        }

        if (_warnedConflict != since || DateTime.UtcNow - _lastConflictWarning >= TimeSpan.FromMinutes(1))
        {
            _warnedConflict = since;
            _lastConflictWarning = DateTime.UtcNow;
            ShowToast(Strings.Get("ToastConflict", (int)Math.Ceiling(left.TotalMinutes)));
        }
        return false;
    }

    void Block(string messageKey = "ToastLimitReached")
    {
        PerformGlobalAction(GlobalAction.Home);
        ShowToast(Strings.Get(messageKey));
    }

    void ShowToast(string text) => Toast.MakeText(this, text, ToastLength.Long)?.Show();

    public override void OnInterrupt() { }

    public override void OnDestroy()
    {
        CancelPending();
        if (_tick != null) _handler?.RemoveCallbacks(_tick);
        _notifier?.Cancel();
        base.OnDestroy();
    }
}
