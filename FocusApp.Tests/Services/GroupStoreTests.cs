using FocusApp.Services;
using FocusApp.Tests.TestSupport;

namespace FocusApp.Tests.Services;

public class GroupStoreTests : StorageTestBase
{
    [Fact]
    public void LoadAll_IsEmpty_Initially()
    {
        Assert.Empty(GroupStore.LoadAll());
    }

    [Fact]
    public void SetOverride_StoresTrimmedGroupName()
    {
        GroupStore.SetOverride("com.bank", "  Banks ");

        Assert.Equal("Banks", GroupStore.LoadAll()["com.bank"]);
    }

    [Fact]
    public void SetOverride_ReplacesPreviousGroup()
    {
        GroupStore.SetOverride("com.bank", "Banks");
        GroupStore.SetOverride("com.bank", "Money");

        Assert.Equal("Money", Assert.Single(GroupStore.LoadAll()).Value);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void SetOverride_WithBlankName_ReturnsAppToAutomaticGroup(string? group)
    {
        GroupStore.SetOverride("com.bank", "Banks");
        GroupStore.SetOverride("com.other", "Other stuff");

        GroupStore.SetOverride("com.bank", group);

        var all = GroupStore.LoadAll();
        Assert.False(all.ContainsKey("com.bank"));
        Assert.True(all.ContainsKey("com.other"));
    }

    [Fact]
    public void SetOverride_WithBlankName_ForUnknownApp_DoesNothing()
    {
        GroupStore.SetOverride("com.unknown", null);

        Assert.Empty(GroupStore.LoadAll());
    }

    [Fact]
    public void LoadAll_IsEmpty_WhenStoredDataIsCorrupt()
    {
        Prefs.Set("group_overrides_json", "{broken");

        Assert.Empty(GroupStore.LoadAll());
    }
}
