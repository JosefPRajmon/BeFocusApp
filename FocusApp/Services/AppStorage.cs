using System.Text.Json;

namespace FocusApp.Services;

/// <summary>
/// The single gateway to persistent key/value storage (MAUI <see cref="Preferences"/>).
/// All stores go through it, so the load/parse/fallback logic lives in one place and
/// unit tests can swap the backing store for an in-memory one.
/// </summary>
static class AppStorage
{
    static IPreferences? _prefs;

    /// <summary>Backing store. Defaults to <see cref="Preferences.Default"/>; tests replace it.</summary>
    internal static IPreferences Prefs
    {
        get => _prefs ??= Preferences.Default;
        set
        {
            _prefs = value;
            AppPolicy.ResetCache(); // cached data belonged to the previous store
        }
    }

    /// <summary>Reads a plain value, or <paramref name="defaultValue"/> when nothing is stored.</summary>
    public static T Get<T>(string key, T defaultValue) => Prefs.Get(key, defaultValue);

    /// <summary>Stores a plain value.</summary>
    public static void Set<T>(string key, T value) => Prefs.Set(key, value);

    /// <summary>
    /// Reads and deserializes the JSON value stored under <paramref name="key"/>.
    /// Returns a new, empty <typeparamref name="T"/> when nothing is stored or the JSON is invalid.
    /// </summary>
    public static T LoadJson<T>(string key) where T : new()
    {
        var json = Prefs.Get(key, "");
        if (string.IsNullOrEmpty(json)) return new();
        try { return JsonSerializer.Deserialize<T>(json) ?? new(); }
        catch (JsonException) { return new(); }
    }

    /// <summary>Serializes <paramref name="value"/> to JSON and stores it under <paramref name="key"/>.</summary>
    public static void SaveJson<T>(string key, T value) =>
        Prefs.Set(key, JsonSerializer.Serialize(value));
}
