using System.Globalization;
using System.Resources;

namespace FocusApp.Localization;

// Jazyk se vybírá automaticky podle jazyka telefonu (cs -> čeština, cokoli jiného -> angličtina)
public static class Strings
{
    static readonly ResourceManager Rm =
        new("FocusApp.Resources.Strings.AppResources", typeof(Strings).Assembly);

    public static string Get(string key) =>
        Rm.GetString(key, CultureInfo.CurrentUICulture) ?? key;

    public static string Get(string key, params object[] args) =>
        string.Format(CultureInfo.CurrentCulture, Get(key), args);
}
