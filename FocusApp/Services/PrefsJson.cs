using System.Text.Json;

namespace FocusApp.Services;

/// <summary>
/// Stores JSON-serialized values in MAUI <see cref="Preferences"/>.
/// Shared by all stores so the load/parse/fallback logic lives in one place.
/// </summary>
static class PrefsJson
{
    /// <summary>
    /// Reads and deserializes the value stored under <paramref name="key"/>.
    /// Returns a new, empty <typeparamref name="T"/> when nothing is stored or the JSON is invalid.
    /// </summary>
    public static T Load<T>(string key) where T : new()
    {
        var json = Preferences.Get(key, "");
        if (string.IsNullOrEmpty(json)) return new();
        try { return JsonSerializer.Deserialize<T>(json) ?? new(); }
        catch (JsonException) { return new(); }
    }

    /// <summary>Serializes <paramref name="value"/> to JSON and stores it under <paramref name="key"/>.</summary>
    public static void Save<T>(string key, T value) =>
        Preferences.Set(key, JsonSerializer.Serialize(value));
}
