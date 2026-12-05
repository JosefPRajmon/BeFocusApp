using FocusApp.Localization;
using FocusApp.Tests.TestSupport;

namespace FocusApp.Tests.Localization;

public class TranslateExtensionTests
{
    [Fact]
    public void ProvideValue_ReturnsTranslationOfKey()
    {
        using var _ = new CultureScope("en-US");
        var ext = new TranslateExtension { Key = "CatOther" };

        Assert.Equal("Other", ext.ProvideValue(null!));
        Assert.Equal("Other", ((IMarkupExtension)ext).ProvideValue(null!));
    }

    [Fact]
    public void ProvideValue_FollowsCurrentCulture()
    {
        using var _ = new CultureScope("cs-CZ");

        Assert.Equal("Ostatní", new TranslateExtension { Key = "CatOther" }.ProvideValue(null!));
    }

    [Fact]
    public void Key_DefaultsToEmpty()
    {
        Assert.Equal("", new TranslateExtension().Key);
    }
}
