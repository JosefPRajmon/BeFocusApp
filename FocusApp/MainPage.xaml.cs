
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
        if (ok)
        {
            var locked = _usage.GetRemaining() <= TimeSpan.Zero;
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
        if (_usage.GetRemaining() <= TimeSpan.Zero) return;

        // porovnání s uloženým stavem: ignoruje přepnutí, které nevyvolal uživatel
        var current = group.All(a => !AppPolicy.IsExempt(a.Package));
        if (e.Value == current) return;

        foreach (var a in group) AppPolicy.SetExempt(a.Package, !e.Value);
        MainThread.BeginInvokeOnMainThread(LoadData);
    }

    async void OnAppTapped(object? sender, TappedEventArgs e)
    {
        if (sender is not Grid { BindingContext: AppUsage app }) return;

        if (_usage.GetRemaining() <= TimeSpan.Zero)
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
                if (others.All(a => AppPolicy.IsExempt(a.Package))) AppPolicy.SetExempt(app.Package, true);
                else if (others.All(a => !AppPolicy.IsExempt(a.Package))) AppPolicy.SetExempt(app.Package, false);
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

        var stored = !AppPolicy.IsExempt(app.Package); // skutečný uložený stav

        if (_usage.GetRemaining() <= TimeSpan.Zero)
        {
            if (e.Value != stored) sw.IsToggled = stored; // zamčeno: vrať přepínač
            return;
        }

        AppPolicy.SetExempt(app.Package, !e.Value);
    }

    private void OnSettingsClicked(object sender, EventArgs e)
    {
        SettingStackLayout.IsVisible = !SettingStackLayout.IsVisible;
    }

    async void OnRulesClicked(object? s, EventArgs e) =>
    await Navigation.PushAsync(new RulesPage(_usage));
}
