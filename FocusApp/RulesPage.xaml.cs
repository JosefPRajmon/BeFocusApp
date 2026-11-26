using FocusApp.Models;
using FocusApp.Services;

namespace FocusApp;

public partial class RulesPage : ContentPage
{
    readonly IUsageService _usage;
    bool _locked;

    public RulesPage(IUsageService usage)
    {
        InitializeComponent();
        _usage = usage;
        AppPicker.ItemsSource = usage.GetTodayUsage().OrderBy(a => a.Name).ToList();
        BaseEntry.Text = RuleStore.BaseMinutes.ToString();
        Reload();
    }

    void Reload()
    {
        RuleList.ItemsSource = RuleStore.Load()
            .GroupBy(r => r.TriggerName)
            .OrderBy(g => g.Key)
            .Select(g => new RuleGroup(g.Key, g.OrderBy(r => r.TriggerMinutes)))
            .ToList();

        var rem = _usage.GetRemaining();
        _locked = rem <= TimeSpan.Zero;
        EditArea.IsEnabled = !_locked;

        var text = _locked
            ? $"🔒 Limit vyčerpán (jsi {(int)Math.Ceiling(-rem.TotalMinutes)} min přes). Nastavení jde měnit, až ti zase zbývá čas."
            : $"Dnes zbývá: {(int)rem.TotalMinutes} min";
        if (!_usage.IsAccessibilityEnabled())
            text += "\n⚠ Blokování je vypnuté (Přístupnost)";
        StatusLabel.Text = text;
    }

    void OnBaseChanged(object? s, EventArgs e)
    {
        if (_locked) return;
        if (int.TryParse(BaseEntry.Text, out var m) && m >= 0)
        {
            RuleStore.BaseMinutes = m;
            Reload();
        }
    }

    async void OnAddClicked(object? s, EventArgs e)
    {
        if (_locked) return;

        if (AppPicker.SelectedItem is not AppUsage app
            || !int.TryParse(TriggerEntry.Text, out var trig) || trig <= 0
            || !int.TryParse(RewardEntry.Text, out var reward) || reward <= 0)
        {
            await DisplayAlert("Chybí údaje", "Vyber aplikaci a zadej obě hodnoty (kladná čísla).", "OK");
            return;
        }

        var rules = RuleStore.Load();
        rules.Add(new Rule
        {
            TriggerPackage = app.Package,
            TriggerName = app.Name,
            TriggerMinutes = trig,
            RewardMinutes = reward
        });
        RuleStore.Save(rules);

        TriggerEntry.Text = RewardEntry.Text = "";
        AppPicker.SelectedItem = null;
        Reload();
    }

    void OnDeleteClicked(object? sender, EventArgs e)
    {
        if (_locked) return;

        if (sender is Button { BindingContext: Rule rule })
        {
            var rules = RuleStore.Load();
            rules.RemoveAll(r => r.Id == rule.Id);
            RuleStore.Save(rules);
            Reload();
        }
    }
}
