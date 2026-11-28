using FocusApp.Localization;

namespace FocusApp.Models;

public class AppUsage
{
    public string Package { get; set; } = "";
    public string Name { get; set; } = "";
    public TimeSpan Time { get; set; }
    // true = aplikace se počítá do limitu a po vyčerpání se blokuje (výchozí pro všechny)
    public bool Limited { get; set; } = true;
    // Výchozí stav podle kategorie (hry a sociální sítě = omezené)
    public bool DefaultLimited { get; set; }
    // false = nastavení je zamčené (limit vyčerpán)
    public bool CanEdit { get; set; } = true;
    // Automatická kategorie z Androidu (Hry, Sociální sítě, ...)
    public string Category { get; set; } = Strings.Get("CatOther");
    // Skutečná skupina: vlastní zařazení uživatele, jinak Category
    public string Group { get; set; } = Strings.Get("CatOther");
    // Ikona aplikace (PNG bajty z Androidu)
    public byte[]? IconBytes { get; set; }
    ImageSource? _icon;
    public ImageSource? Icon => IconBytes == null ? null : _icon ??= ImageSource.FromStream(() => new MemoryStream(IconBytes));
    public string TimeText => Time.TotalMinutes < 1 ? "<1 min" : $"{(int)Time.TotalHours} h {Time.Minutes} min";
}
