using FocusApp.Interface;
using FocusApp.Localization;
using FocusApp.Models;
using FocusApp.Services;

namespace FocusApp;

/// <summary>
/// Rules screen: base budget, adding/removing reward rules and ordering training apps.
/// Everything is read-only while settings are locked.
/// </summary>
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
        SettingsLockSwitch.IsToggled = SettingsLock.Enabled;
        Reload();
    }

    /// <summary>Reloads the rule list and the status line (remaining time, lock, warnings).</summary>
    void Reload()
    {
        RuleList.ItemsSource = RuleStore.LoadGrouped()
            .Select(g => new RuleGroup(g.First().TriggerName, g.Key, g))
            .ToList();

        var rem = _usage.GetRemaining();
        _locked = _usage.IsLocked();
        EditArea.IsEnabled = !_locked;

        string text;
        if (!SetupState.IsComplete)
            text = Strings.Get("SetupStatus");
        else
        {
            text = _locked
                ? Strings.Get("LockedStatus", (int)Math.Ceiling(-rem.TotalMinutes))
                : Strings.Get("RemainingToday", (int)rem.TotalMinutes);
            if (!_usage.IsAccessibilityEnabled())
                text += "\n" + Strings.Get("BlockingOffWarning");
        }
        StatusLabel.Text = text;
    }

    void OnMoveUp(object? sender, EventArgs e) => MoveGroup(sender, -1);
    void OnMoveDown(object? sender, EventArgs e) => MoveGroup(sender, +1);

    void MoveGroup(object? sender, int delta)
    {
        if (_locked) return;
        if (sender is Button { BindingContext: RuleGroup group })
        {
            RuleStore.Move(group.Package, delta);
            Reload();
        }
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

    void OnSettingsLockToggled(object? s, ToggledEventArgs e)
    {
        // While locked the switch cannot be changed (it must not be possible to turn the protection off)
        if (_locked)
        {
            if (SettingsLockSwitch.IsToggled != SettingsLock.Enabled) SettingsLockSwitch.IsToggled = SettingsLock.Enabled;
            return;
        }
        SettingsLock.Enabled = e.Value;
    }

    async void OnAddClicked(object? s, EventArgs e)
    {
        if (_locked) return;

        if (AppPicker.SelectedItem is not AppUsage app
            || !int.TryParse(TriggerEntry.Text, out var trig) || trig <= 0
            || !int.TryParse(RewardEntry.Text, out var reward) || reward <= 0)
        {
            await DisplayAlertAsync(Strings.Get("MissingDataTitle"), Strings.Get("MissingDataMessage"), Strings.Get("Ok"));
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
