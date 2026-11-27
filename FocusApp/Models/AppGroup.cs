namespace FocusApp.Models;

// Skupina aplikací v hlavním seznamu (hlavička s názvem, součtem času a společným přepínačem)
public class AppGroup : List<AppUsage>
{
    public string Name { get; }
    public AppGroup(string name, IEnumerable<AppUsage> items) : base(items) => Name = name;

    public TimeSpan Total => TimeSpan.FromTicks(this.Sum(a => a.Time.Ticks));
    public string TotalText => Total.TotalMinutes < 1 ? "<1 min" : $"{(int)Total.TotalHours} h {Total.Minutes} min";

    // true = všechny aplikace ve skupině jsou omezené
    public bool Limited { get; set; }
    public bool CanEdit { get; set; } = true;
}
