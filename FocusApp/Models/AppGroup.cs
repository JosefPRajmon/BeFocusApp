namespace FocusApp.Models;

/// <summary>
/// A group of apps in the main list: header with the group name, total time and a shared switch.
/// </summary>
public class AppGroup : List<AppUsage>
{
    public string Name { get; }
    public AppGroup(string name, IEnumerable<AppUsage> items) : base(items) => Name = name;

    /// <summary>Total time of all apps in the group today.</summary>
    public TimeSpan Total => TimeSpan.FromTicks(this.Sum(a => a.Time.Ticks));
    public string TotalText => TimeFormat.Duration(Total);

    /// <summary><c>true</c> = every app in the group is limited.</summary>
    public bool Limited { get; set; }

    /// <summary><c>false</c> = settings are locked (budget used up).</summary>
    public bool CanEdit { get; set; } = true;
}
