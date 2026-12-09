using FocusApp.Interface;
using FocusApp.Localization;
using FocusApp.Models;
using FocusApp.Services;

namespace FocusApp;

/// <summary>
/// Home screen: today's usage grouped by category or custom group, per-app and per-group limit switches,
/// permission buttons and the first-run setup.
/// </summary>
public partial class MainPage : ContentPage
{
    readonly IUsageService _usage;
    readonly INotificationService _notif;

    /// <summary>Each permission prompt is shown at most once per app run (the buttons stay on the page).</summary>
    static bool _usagePrompted, _accessibilityPrompted;

    /// <summary>Apps currently shown in the list.</summary>
    List<AppUsage> _apps = new();

    public MainPage(IUsageService usage, INotificationService notif)
    {
        InitializeComponent();
        _usage = usage;
        _notif = notif;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        LoadData();
        await PromptMissingPermissionAsync();
    }

    /// <summary>
    /// Asks before opening system settings, and only for a permission that is really missing:
    /// usage access first, then the accessibility service. Each prompt appears at most once per run.
    /// </summary>
    async Task PromptMissingPermissionAsync()
    {
        if (!_usage.HasUsagePermission())
        {
            if (_usagePrompted) return;
            _usagePrompted = true;
            if (await DisplayAlertAsync(Strings.Get("UsagePromptTitle"), Strings.Get("UsagePromptMessage"),
                    Strings.Get("Enable"), Strings.Get("Later")))
                _usage.OpenUsageSettings();
            return;
        }

        if (_usage.IsAccessibilityEnabled() || _accessibilityPrompted) return;
        _accessibilityPrompted = true;
        if (await DisplayAlertAsync(Strings.Get("AccPromptTitle"), Strings.Get("AccPromptMessage"),
                Strings.Get("Enable"), Strings.Get("Later")))
            _usage.OpenAccessibilitySettings();
    }

    /// <summary>Reloads the app list, the setup state and the notification.</summary>
    void LoadData()
    {
        var ok = _usage.HasUsagePermission();
        UsageBtn.IsVisible = !ok;

        var setup = !SetupState.IsComplete;
        SetupLabel.IsVisible = SaveSetupBtn.IsVisible = setup;
        if (setup) SettingStackLayout.IsVisible = true;

        if (ok)
        {
            var locked = _usage.IsLocked();
            _apps = _usage.GetTodayUsage();
            foreach (var a in _apps) a.CanEdit = !locked;

            List.ItemsSource = _apps
                .GroupBy(a => a.Group)
                .Select(g => new AppGroup(g.Key, g) { Limited = g.All(a => a.Limited), CanEdit = !locked })
                .OrderByDescending(g => g.Total)
                .ToList();

            if (!_notif.HasPermission()) _notif.RequestPermission();
            if (_usage.IsAccessibilityEnabled()) _notif.Refresh();
        }
        Refresh.IsRefreshing = false;
    }

    /// <summary>Group switch: applies the state to every app in the group.</summary>
    void OnGroupToggled(object? sender, ToggledEventArgs e)
    {
        if (sender is not Switch { BindingContext: AppGroup group }) return;
        if (_usage.IsLocked()) return;

        // Ignore the event raised by binding when the list is (re)loaded
        var current = group.All(AppPolicy.IsLimited);
        if (e.Value == current) return;

        AppPolicy.SetLimited(group.Select(a => a.Package), e.Value);
        MainThread.BeginInvokeOnMainThread(LoadData);
    }

    /// <summary>App switch: stores the choice, or reverts the switch when settings are locked.</summary>
    void OnBlockToggled(object? sender, ToggledEventArgs e)
    {
        if (sender is not Switch { BindingContext: AppUsage app } sw) return;

        var stored = AppPolicy.IsLimited(app);
        if (_usage.IsLocked())
        {
            if (e.Value != stored) sw.IsToggled = stored;
            return;
        }
        if (e.Value != stored) AppPolicy.SetLimited(app.Package, e.Value);
    }

    /// <summary>Tapping an app lets the user move it to another group, a new group or back to its automatic group.</summary>
    async void OnAppTapped(object? sender, TappedEventArgs e)
    {
        if (sender is not Grid { BindingContext: AppUsage app }) return;

        if (_usage.IsLocked())
        {
            await DisplayAlertAsync(Strings.Get("LockedTitle"), Strings.Get("LockedGroupsMessage"), Strings.Get("Ok"));
            return;
        }

        var newGroup = Strings.Get("NewGroupOption");
        var auto = Strings.Get("AutoGroupOption");
        var cancel = Strings.Get("Cancel");
        var names = _apps.Select(a => a.Group).Distinct().OrderBy(n => n).ToList();

        var choice = await DisplayActionSheetAsync(Strings.Get("GroupFor", app.Name), cancel, null,
            names.Concat(new[] { newGroup, auto }).ToArray());
        if (choice == null || choice == cancel) return;

        if (choice == auto)
        {
            GroupStore.SetOverride(app.Package, null);
        }
        else
        {
            string? name = choice;
            if (choice == newGroup)
            {
                name = await DisplayPromptAsync(Strings.Get("NewGroupTitle"), Strings.Get("NewGroupPrompt"));
                if (string.IsNullOrWhiteSpace(name)) return;
            }

            // Adopt the group's state if all other members agree
            var others = _apps.Where(a => a.Group == name && a.Package != app.Package).ToList();
            if (others.Count > 0)
            {
                if (others.All(AppPolicy.IsLimited)) AppPolicy.SetLimited(app.Package, true);
                else if (!others.Any(AppPolicy.IsLimited)) AppPolicy.SetLimited(app.Package, false);
            }
            GroupStore.SetOverride(app.Package, name);
        }
        LoadData();
    }

    void OnRefresh(object? s, EventArgs e) => LoadData();
    void OnUsageClicked(object? s, EventArgs e) => _usage.OpenUsageSettings();
    void OnAccessibilityClicked(object? s, EventArgs e) => _usage.OpenAccessibilitySettings();
    void OnSettingsClicked(object? s, EventArgs e) => SettingStackLayout.IsVisible = !SettingStackLayout.IsVisible;

    async void OnRulesClicked(object? s, EventArgs e) =>
        await Navigation.PushAsync(new RulesPage(_usage));

    /// <summary>Finishes the first-run setup; from then on blocking and the settings lock are active.</summary>
    async void OnSetupSaveClicked(object? sender, EventArgs e)
    {
        if (!_usage.HasUsagePermission() || !_usage.IsAccessibilityEnabled())
        {
            await DisplayAlertAsync(Strings.Get("SetupMissingTitle"), Strings.Get("SetupMissingMessage"), Strings.Get("Ok"));
            return;
        }

        if (!await DisplayAlertAsync(Strings.Get("SetupConfirmTitle"), Strings.Get("SetupConfirmMessage"),
                Strings.Get("SetupConfirmYes"), Strings.Get("Cancel")))
            return;

        // Store the current state of every app explicitly, so exactly what the list shows applies
        foreach (var a in _apps) AppPolicy.SetLimited(a.Package, AppPolicy.IsLimited(a));

        SetupState.Complete();
        LoadData();
    }
}
