using System.Globalization;
using System.Resources;

namespace FocusApp.Localization;

/// <summary>
/// Access to localized strings in <c>Resources/Strings/AppResources*.resx</c>.
/// The language follows the device: Czech for <c>cs</c>, English for anything else.
/// </summary>
public static class Strings
{
    static readonly ResourceManager Rm =
        new("FocusApp.Resources.Strings.AppResources", typeof(Strings).Assembly);

    /// <summary>Returns the string for <paramref name="key"/>, or the key itself if it is missing.</summary>
    public static string Get(string key) =>
        Rm.GetString(key, CultureInfo.CurrentUICulture) ?? key;

    /// <summary>Returns the string for <paramref name="key"/> formatted with <paramref name="args"/>.</summary>
    public static string Get(string key, params object[] args) =>
        string.Format(CultureInfo.CurrentCulture, Get(key), args);
}
