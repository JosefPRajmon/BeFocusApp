using FocusApp.Models;
using FocusApp.Services;
using FocusApp.Tests.TestSupport;

namespace FocusApp.Tests.Services;

public class AppPolicyTests : StorageTestBase
{
    const string Key = "exempt_packages";

    [Fact]
    public void GetExplicit_IsNull_WhenUserNeverChose()
    {
        Assert.Null(AppPolicy.GetExplicit("com.app"));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void SetLimited_StoresChoice(bool limited)
    {
        AppPolicy.SetLimited("com.app", limited);

        Assert.Equal(limited, AppPolicy.GetExplicit("com.app"));
    }

    [Fact]
    public void SetLimited_OverwritesPreviousChoice()
    {
        AppPolicy.SetLimited("com.app", true);
        AppPolicy.SetLimited("com.app", false);

        Assert.False(AppPolicy.GetExplicit("com.app"));
    }

    [Fact]
    public void SetLimited_ForSeveralPackages_StoresAll_AndKeepsOthers()
    {
        AppPolicy.SetLimited("com.other", false);

        AppPolicy.SetLimited(new[] { "com.a", "com.b" }, true);

        Assert.True(AppPolicy.GetExplicit("com.a"));
        Assert.True(AppPolicy.GetExplicit("com.b"));
        Assert.False(AppPolicy.GetExplicit("com.other"));
    }

    [Fact]
    public void SetLimited_PersistsToStorage()
    {
        AppPolicy.SetLimited("com.a", true);

        AppPolicy.ResetCache();

        Assert.True(AppPolicy.GetExplicit("com.a"));
        Assert.Equal("{\"com.a\":true}", Raw(Key));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void IsLimited_FallsBackToDefault_WithoutChoice(bool defaultLimited)
    {
        Assert.Equal(defaultLimited, AppPolicy.IsLimited("com.app", defaultLimited));
    }

    [Theory]
    [InlineData(true, false)]
    [InlineData(false, true)]
    public void IsLimited_ExplicitChoiceWinsOverDefault(bool choice, bool defaultLimited)
    {
        AppPolicy.SetLimited("com.app", choice);

        Assert.Equal(choice, AppPolicy.IsLimited("com.app", defaultLimited));
    }

    [Fact]
    public void IsLimited_ForAppUsage_UsesItsCategoryDefault()
    {
        var game = new AppUsage { Package = "com.game", DefaultLimited = true };
        var tool = new AppUsage { Package = "com.tool", DefaultLimited = false };

        Assert.True(AppPolicy.IsLimited(game));
        Assert.False(AppPolicy.IsLimited(tool));

        AppPolicy.SetLimited("com.game", false);
        Assert.False(AppPolicy.IsLimited(game));
    }

    [Fact]
    public void IsLimited_ForAppUsage_IgnoresTheDisplayedLimitedFlag()
    {
        // AppUsage.Limited is only what the list shows; the stored policy is the source of truth
        var app = new AppUsage { Package = "com.app", DefaultLimited = false, Limited = true };

        Assert.False(AppPolicy.IsLimited(app));
    }

    [Fact]
    public void LegacyPipeFormat_IsTreatedAsNoChoices()
    {
        Prefs.Set(Key, "com.a|com.b");
        AppPolicy.ResetCache();

        Assert.Null(AppPolicy.GetExplicit("com.a"));
    }
}
