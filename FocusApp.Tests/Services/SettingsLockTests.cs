using FocusApp.Services;
using FocusApp.Tests.TestSupport;

namespace FocusApp.Tests.Services;

public class SettingsLockTests : StorageTestBase
{
    static readonly TimeSpan UsedUp = TimeSpan.Zero;
    static readonly TimeSpan TimeLeft = TimeSpan.FromMinutes(5);

    static void EnableAfterSetup()
    {
        SetupState.Complete();
        SettingsLock.Enabled = true;
    }

    [Fact]
    public void IsOff_ByDefault()
    {
        Assert.False(SettingsLock.Enabled);
    }

    [Fact]
    public void Enabled_IsStored()
    {
        SettingsLock.Enabled = true;
        Assert.True(SettingsLock.Enabled);

        SettingsLock.Enabled = false;
        Assert.False(SettingsLock.Enabled);
    }

    [Theory]
    [InlineData("com.android.settings")]
    [InlineData("com.samsung.accessibility")]
    [InlineData("com.android.vending")]
    [InlineData("com.sec.android.app.samsungapps")]
    [InlineData("com.android.packageinstaller")]
    [InlineData("com.google.android.packageinstaller")]
    public void SettingsStoresAndUninstaller_AreProtected(string pkg)
    {
        Assert.True(SettingsLock.IsProtected(pkg));
    }

    [Theory]
    [InlineData("com.android.chrome")]
    [InlineData("com.android.phone")]
    [InlineData("com.sec.android.app.launcher")]
    public void OtherApps_AreNotProtected(string pkg)
    {
        Assert.False(SettingsLock.IsProtected(pkg));
    }

    [Fact]
    public void Blocks_ProtectedPackage_WhenEnabledAndTimeIsUsedUp()
    {
        EnableAfterSetup();

        Assert.True(SettingsLock.ShouldBlock("com.android.settings", UsedUp));
        Assert.True(SettingsLock.ShouldBlock("com.android.settings", TimeSpan.FromMinutes(-3)));
    }

    [Fact]
    public void DoesNotBlock_WhileTimeIsLeft()
    {
        EnableAfterSetup();

        Assert.False(SettingsLock.ShouldBlock("com.android.settings", TimeLeft));
    }

    [Fact]
    public void DoesNotBlock_WhenSwitchedOff()
    {
        SetupState.Complete();

        Assert.False(SettingsLock.ShouldBlock("com.android.settings", UsedUp));
    }

    [Fact]
    public void DoesNotBlock_BeforeSetupIsComplete()
    {
        SettingsLock.Enabled = true;

        Assert.False(SettingsLock.ShouldBlock("com.android.settings", UsedUp));
    }

    [Fact]
    public void DoesNotBlock_OtherApps()
    {
        EnableAfterSetup();

        Assert.False(SettingsLock.ShouldBlock("com.android.chrome", UsedUp));
    }
}
