using Android.App;
using Android.Content;
using Android.Content.PM;
using FocusApp.Interface;
using FocusApp.Localization;
using FocusApp.Services;

namespace FocusApp.Platforms.Android;

/// <summary>
/// Persistent notification: minutes remaining plus the nearest rule for each training app.
/// Uses only the standard Android API (no AndroidX or extra NuGet packages).
/// </summary>
public class StatusNotifier : INotificationService
{
    const string ChannelId = "focus_status";
    const int NotifId = 1001;
    const string PostNotifications = "android.permission.POST_NOTIFICATIONS";

    static Context Ctx => global::Android.App.Application.Context;
    static NotificationManager? Manager => (NotificationManager?)Ctx.GetSystemService(Context.NotificationService);

    public StatusNotifier() => EnsureChannel();

    public bool HasPermission()
    {
        if (!OperatingSystem.IsAndroidVersionAtLeast(33)) return true;
        return Ctx.CheckSelfPermission(PostNotifications) == Permission.Granted;
    }

    public void RequestPermission()
    {
        if (HasPermission()) return;
        var activity = Platform.CurrentActivity;
        if (activity == null) return;
        activity.RequestPermissions(new[] { PostNotifications }, 1001);
    }

    /// <summary>Removes the notification (e.g. when the blocker service stops).</summary>
    public void Cancel() => Manager?.Cancel(NotifId);

    public void Refresh()
    {
        if (!HasPermission()) return;
        if (!SetupState.IsComplete) { Cancel(); return; }

        var totals = UsageService.ComputeTotals();
        var remaining = RuleEngine.Remaining(totals, UsageService.IsLimited);
        var progress = RuleEngine.Progress(totals);

        var title = remaining > TimeSpan.Zero
            ? Strings.Get("NotifRemaining", (int)remaining.TotalMinutes)
            : Strings.Get("NotifOverLimit", (int)Math.Ceiling(-remaining.TotalMinutes));

        static string Line(AppProgress p) => p.Next == null
            ? Strings.Get("NotifDone", p.Name)
            : Strings.Get("NotifNext", p.Name, p.UsedMinutes, p.Next.TriggerMinutes, p.Next.RewardMinutes);

        // Lines are in the order the user set on the rules page
        var lines = progress.Select(Line).ToList();
        if (lines.Count == 0) lines.Add(Strings.Get("NotifNoRules"));

        // The summary line and the tap action belong to the first app (in the user's order) with an unmet rule
        var unmet = progress.Where(p => p.Next != null).ToList();
        var summary = unmet.Count > 0 ? Line(unmet[0]) : lines[0];
        var target = unmet.FirstOrDefault()?.Package ?? Ctx.PackageName!;

        var iconId = SmallIconId();

        var builder = OperatingSystem.IsAndroidVersionAtLeast(26)
            ? new Notification.Builder(Ctx, ChannelId)
            : new Notification.Builder(Ctx);

        builder.SetSmallIcon(iconId);
        builder.SetContentTitle(title);
        builder.SetContentText(summary);
        builder.SetStyle(new Notification.BigTextStyle().BigText(string.Join("\n", lines)));
        builder.SetOngoing(true);
        builder.SetOnlyAlertOnce(true);
        builder.SetShowWhen(false);
        builder.SetCategory(Notification.CategoryStatus);

        var content = Launch(target, 0);
        if (content != null) builder.SetContentIntent(content);

        // Action buttons for training apps with unmet rules (Android shows max. 3)
        if (OperatingSystem.IsAndroidVersionAtLeast(23))
        {
            var req = 1;
            foreach (var p in unmet.Take(3))
            {
                var pi = Launch(p.Package, req++);
                if (pi == null) continue;

                var icon = global::Android.Graphics.Drawables.Icon.CreateWithResource(Ctx, iconId);
                var action = new Notification.Action.Builder(icon, Strings.Get("NotifOpen", p.Name), pi).Build();
                builder.AddAction(action);
            }
        }

        Manager?.Notify(NotifId, builder.Build());
    }

    /// <summary>Intent that opens <paramref name="pkg"/>; <c>null</c> if the app has no launcher activity.</summary>
    static PendingIntent? Launch(string pkg, int requestCode)
    {
        var intent = Ctx.PackageManager?.GetLaunchIntentForPackage(pkg);
        if (intent == null) return null;
        intent.AddFlags(ActivityFlags.NewTask | ActivityFlags.ResetTaskIfNeeded);
        return PendingIntent.GetActivity(Ctx, requestCode, intent,
            PendingIntentFlags.Immutable | PendingIntentFlags.UpdateCurrent);
    }

    static int SmallIconId()
    {
        var id = Ctx.Resources?.GetIdentifier("ic_stat_focus", "drawable", Ctx.PackageName) ?? 0;
        return id != 0 ? id : global::Android.Resource.Drawable.IcDialogInfo;
    }

    static void EnsureChannel()
    {
        if (!OperatingSystem.IsAndroidVersionAtLeast(26)) return;
        var channel = new NotificationChannel(ChannelId, Strings.Get("NotifChannelName"), NotificationImportance.Low)
        {
            Description = Strings.Get("NotifChannelDesc")
        };
        channel.SetShowBadge(false);
        Manager?.CreateNotificationChannel(channel);
    }
}
