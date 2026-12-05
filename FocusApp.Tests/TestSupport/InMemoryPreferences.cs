namespace FocusApp.Tests.TestSupport;

/// <summary>In-memory replacement for MAUI <see cref="IPreferences"/> (the real one needs a device).</summary>
public sealed class InMemoryPreferences : IPreferences
{
    readonly Dictionary<string, object?> _values = new();

    static string K(string key, string? sharedName) => $"{sharedName}|{key}";

    public bool ContainsKey(string key, string? sharedName = null) => _values.ContainsKey(K(key, sharedName));
    public void Remove(string key, string? sharedName = null) => _values.Remove(K(key, sharedName));
    public void Clear(string? sharedName = null)
    {
        foreach (var k in _values.Keys.Where(k => k.StartsWith($"{sharedName}|")).ToList()) _values.Remove(k);
    }

    public void Set<T>(string key, T value, string? sharedName = null) => _values[K(key, sharedName)] = value;

    public T Get<T>(string key, T defaultValue, string? sharedName = null) =>
        _values.TryGetValue(K(key, sharedName), out var v) && v is T t ? t : defaultValue;
}
