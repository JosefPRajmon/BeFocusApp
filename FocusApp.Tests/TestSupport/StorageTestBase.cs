using System.Globalization;
using FocusApp.Services;

namespace FocusApp.Tests.TestSupport;

/// <summary>
/// Base class for tests touching storage: every test gets a fresh, empty in-memory store
/// and runs with the default (English) UI culture.
/// </summary>
public abstract class StorageTestBase : IDisposable
{
    protected InMemoryPreferences Prefs { get; } = new();
    readonly CultureScope _culture = new(CultureInfo.InvariantCulture);

    protected StorageTestBase() => AppStorage.Prefs = Prefs;

    /// <summary>Raw stored string, to check what actually gets persisted.</summary>
    protected string Raw(string key) => Prefs.Get(key, "");

    public void Dispose()
    {
        _culture.Dispose();
        GC.SuppressFinalize(this);
    }
}
