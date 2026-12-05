using FocusApp.Models;
using FocusApp.Tests.TestSupport;

namespace FocusApp.Tests.Models;

public class AppGroupTests : StorageTestBase
{
    static AppUsage App(string pkg, double minutes) => new() { Package = pkg, Time = TimeSpan.FromMinutes(minutes) };

    [Fact]
    public void Constructor_KeepsNameAndItems()
    {
        var a = App("a", 1);
        var b = App("b", 2);

        var group = new AppGroup("Games", new[] { a, b });

        Assert.Equal("Games", group.Name);
        Assert.Equal(new[] { a, b }, group);
    }

    [Fact]
    public void Total_SumsTimeOfAllApps()
    {
        var group = new AppGroup("Games", new[] { App("a", 30), App("b", 45.5) });

        Assert.Equal(TimeSpan.FromMinutes(75.5), group.Total);
        Assert.Equal("1 h 15 min", group.TotalText);
    }

    [Fact]
    public void Total_IsZero_ForEmptyGroup()
    {
        var group = new AppGroup("Empty", Array.Empty<AppUsage>());

        Assert.Equal(TimeSpan.Zero, group.Total);
        Assert.Equal("<1 min", group.TotalText);
    }

    [Fact]
    public void Defaults_AreNotLimitedButEditable()
    {
        var group = new AppGroup("Games", Array.Empty<AppUsage>());

        Assert.False(group.Limited);
        Assert.True(group.CanEdit);
    }
}
