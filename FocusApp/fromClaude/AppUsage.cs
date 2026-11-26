namespace FocusApp.Models;

public class AppUsage
{
    public string Package { get; set; } = "";
    public string Name { get; set; } = "";
    public TimeSpan Time { get; set; }
    // true = aplikace se počítá do limitu a po vyčerpání se blokuje (výchozí pro všechny)
    public bool Limited { get; set; } = true;
    // false = nastavení je zamčené (limit vyčerpán)
    public bool CanEdit { get; set; } = true;
    public string TimeText => Time.TotalMinutes < 1 ? "<1 min" : $"{(int)Time.TotalHours} h {Time.Minutes} min";
}
