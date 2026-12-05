using FocusApp.Services;
using FocusApp.Tests.TestSupport;

namespace FocusApp.Tests.Services;

public class AppStorageTests : StorageTestBase
{
    [Fact]
    public void Get_ReturnsDefault_WhenKeyIsMissing()
    {
        Assert.Equal(42, AppStorage.Get("missing", 42));
        Assert.False(AppStorage.Get("missing", false));
    }

    [Fact]
    public void Set_ThenGet_ReturnsStoredValue()
    {
        AppStorage.Set("number", 7);
        AppStorage.Set("flag", true);

        Assert.Equal(7, AppStorage.Get("number", 0));
        Assert.True(AppStorage.Get("flag", false));
    }

    [Fact]
    public void LoadJson_ReturnsEmpty_WhenKeyIsMissing()
    {
        Assert.Empty(AppStorage.LoadJson<List<string>>("missing"));
    }

    [Theory]
    [InlineData("not json")]
    [InlineData("{\"a\":")]
    [InlineData("a|b|c")]          // legacy pipe-separated format
    [InlineData("{\"x\":1}")]      // valid JSON of the wrong shape
    public void LoadJson_ReturnsEmpty_WhenStoredJsonIsInvalid(string stored)
    {
        Prefs.Set("key", stored);

        Assert.Empty(AppStorage.LoadJson<List<string>>("key"));
    }

    [Fact]
    public void LoadJson_ReturnsEmpty_WhenStoredJsonIsNull()
    {
        Prefs.Set("key", "null");

        Assert.NotNull(AppStorage.LoadJson<List<string>>("key"));
    }

    [Fact]
    public void SaveJson_ThenLoadJson_RoundTrips()
    {
        var value = new Dictionary<string, bool> { ["a"] = true, ["b"] = false };

        AppStorage.SaveJson("key", value);

        Assert.Equal(value, AppStorage.LoadJson<Dictionary<string, bool>>("key"));
        Assert.Equal("{\"a\":true,\"b\":false}", Raw("key"));
    }

    [Fact]
    public void ReplacingTheStore_DropsCachedAppPolicy()
    {
        AppPolicy.SetLimited("com.game", true);

        AppStorage.Prefs = new InMemoryPreferences();

        Assert.Null(AppPolicy.GetExplicit("com.game"));
    }
}
