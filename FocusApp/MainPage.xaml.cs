using FocusApp.Models;
using FocusApp.Services;

namespace FocusApp;

public partial class MainPage : ContentPage
{
    readonly IUsageService _usage;

    public MainPage(IUsageService usage)
    {
        InitializeComponent();
        _usage = usage;
    }

    static bool _prompted;

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        LoadData();

        if (_usage.IsAccessibilityEnabled()) { _prompted = false; return; }
        if (_prompted) return;
        _prompted = true;

        if (await DisplayAlert("Blokování je vypnuté",
                "Bez zapnuté služby v Přístupnosti se nic neblokuje.", "Zapnout", "Později"))
            _usage.OpenAccessibilitySettings();
    }

    void LoadData()
    {
        var ok = _usage.HasUsagePermission();
        UsageBtn.IsVisible = !ok;
        if (ok)
        {
            var locked = _usage.GetRemaining() <= TimeSpan.Zero;
            var apps = _usage.GetTodayUsage();
            foreach (var a in apps) a.CanEdit = !locked;
            List.ItemsSource = apps;
        }
        Refresh.IsRefreshing = false;
    }

    void OnRefresh(object? s, EventArgs e) => LoadData();
    void OnUsageClicked(object? s, EventArgs e) => _usage.OpenUsageSettings();
    void OnAccessibilityClicked(object? s, EventArgs e) => _usage.OpenAccessibilitySettings();

    void OnBlockToggled(object? sender, ToggledEventArgs e)
    {
        if (sender is Switch { BindingContext: AppUsage app })
            AppPolicy.Set(app.Package, e.Value);
    }

    private void OnSettingsClicked(object sender, EventArgs e)
    {
        SettingStackLayout.IsVisible = !SettingStackLayout.IsVisible;
    }

    async void OnRulesClicked(object? s, EventArgs e) =>
    await Navigation.PushAsync(new RulesPage(_usage));
}
