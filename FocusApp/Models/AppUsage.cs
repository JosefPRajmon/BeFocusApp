using FocusApp.Localization;

namespace FocusApp.Models;

/// <summary>One installed app with its usage today, shown as a row in the main list.</summary>
public class AppUsage
{
    /// <summary>Android package name, e.g. <c>com.instagram.android</c>.</summary>
    public string Package { get; set; } = "";

    /// <summary>Display name of the app.</summary>
    public string Name { get; set; } = "";

    /// <summary>Foreground time today.</summary>
    public TimeSpan Time { get; set; }

    /// <summary><c>true</c> = the app counts against the budget and is blocked once it is used up.</summary>
    public bool Limited { get; set; } = true;

    /// <summary>Default state derived from the category (games and social apps are limited).</summary>
    public bool DefaultLimited { get; set; }

    /// <summary><c>false</c> = settings are locked (budget used up).</summary>
    public bool CanEdit { get; set; } = true;

    /// <summary>Localized automatic category from Android (Games, Social, ...).</summary>
    public string Category { get; set; } = Strings.Get("CatOther");

    /// <summary>Effective group: the user's custom group if set, otherwise <see cref="Category"/>.</summary>
    public string Group { get; set; } = Strings.Get("CatOther");

    /// <summary>App icon as PNG bytes rendered on Android.</summary>
    public byte[]? IconBytes { get; set; }

    ImageSource? _icon;
    public ImageSource? Icon => IconBytes == null ? null : _icon ??= ImageSource.FromStream(() => new MemoryStream(IconBytes));

    public string TimeText => TimeFormat.Duration(Time);
}
