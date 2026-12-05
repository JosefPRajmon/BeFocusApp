using FocusApp.Models;
using FocusApp.Tests.TestSupport;

namespace FocusApp.Tests.Models;

public class AppUsageTests : StorageTestBase
{
    [Fact]
    public void Defaults_AreLimitedEditableAndOther()
    {
        var app = new AppUsage();

        Assert.True(app.Limited);
        Assert.True(app.CanEdit);
        Assert.False(app.DefaultLimited);
        Assert.Equal("Other", app.Category);
        Assert.Equal("Other", app.Group);
        Assert.Equal("", app.Package);
        Assert.Equal(TimeSpan.Zero, app.Time);
    }

    [Fact]
    public void TimeText_UsesSharedFormat()
    {
        Assert.Equal("1 h 5 min", new AppUsage { Time = TimeSpan.FromMinutes(65) }.TimeText);
        Assert.Equal("<1 min", new AppUsage().TimeText);
    }

    [Fact]
    public void Icon_IsNull_WithoutIconBytes()
    {
        Assert.Null(new AppUsage().Icon);
    }

    [Fact]
    public void Icon_IsCreatedOnce_FromIconBytes()
    {
        var app = new AppUsage { IconBytes = new byte[] { 1, 2, 3 } };

        var first = app.Icon;

        Assert.NotNull(first);
        Assert.Same(first, app.Icon);
    }
}
