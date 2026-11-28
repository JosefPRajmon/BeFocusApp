
using FocusApp.Interface;
using FocusApp.Localization;
using FocusApp.Models;
using FocusApp.Services;

namespace FocusApp;

public partial class MainPage : ContentPage
{
    readonly IUsageService _usage;
    readonly INotificationService _notif;

    public MainPage(IUsageService usage, INotificationService notif)
    {
        InitializeComponent();
        _usage = usage;
        _notif = notif;

    }

    static bool _prompted;

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        LoadData();

        if (_usage.IsAccessibilityEnabled()) { _prompted = false; return; }
        if (_prompted) return;
        _prompted = true;
        _usage.OpenUsageSettings();

        await Task.Delay(2000);
        if (await DisplayAlertAsync(Strings.Get("AccPromptTitle"), Strings.Get("AccPromptMessage"),
        Strings.Get("Enable"), Strings.Get("Later")))
            _usage.OpenAccessibilitySettings();
    }

    List<AppUsage> _apps = new();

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

    void OnGroupToggled(object? sender, ToggledEventArgs e)
    {
        if (sender is not Switch { BindingContext: AppGroup group }) return;
        if (_usage.IsLocked()) return;

        var current = group.All(AppPolicy.IsLimited);
        if (e.Value == current) return;

        AppPolicy.SetLimited(group.Select(a => a.Package), e.Value);
        MainThread.BeginInvokeOnMainThread(LoadData);
    }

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

            // převezmi stav skupiny, pokud jsou všichni ostatní členové stejní
            var others = _apps.Where(a => a.Group == name && a.Package != app.Package).ToList();
            if (others.Count > 0)
            {
                if (others.All(a => AppPolicy.IsLimited(a))) AppPolicy.SetLimited(app.Package, true);
                else if (others.All(a => !AppPolicy.IsLimited(a))) AppPolicy.SetLimited(app.Package, false);
            }
            GroupStore.SetOverride(app.Package, name);
        }
        LoadData();
    }
    void OnRefresh(object? s, EventArgs e) => LoadData();
    void OnUsageClicked(object? s, EventArgs e) => _usage.OpenUsageSettings();
    void OnAccessibilityClicked(object? s, EventArgs e) => _usage.OpenAccessibilitySettings();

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
    private void OnSettingsClicked(object sender, EventArgs e)
    {
        SettingStackLayout.IsVisible = !SettingStackLayout.IsVisible;
    }

    async void OnRulesClicked(object? s, EventArgs e) =>
    await Navigation.PushAsync(new RulesPage(_usage));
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

        // zapiš aktuální volby u všech aplikací, ať platí přesně to, co je v seznamu
        foreach (var a in _apps) AppPolicy.SetLimited(a.Package, AppPolicy.IsLimited(a));

        SetupState.Complete();
        LoadData();
    }
}
