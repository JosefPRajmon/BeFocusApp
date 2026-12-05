using FocusApp.Services;

namespace FocusApp.Tests.Services;

public class AppCategoriesTests
{
    [Theory]
    [InlineData(0, "CatGames")]
    [InlineData(1, "CatAudio")]
    [InlineData(2, "CatVideo")]
    [InlineData(3, "CatImage")]
    [InlineData(4, "CatSocial")]
    [InlineData(5, "CatNews")]
    [InlineData(6, "CatMaps")]
    [InlineData(7, "CatProductivity")]
    [InlineData(8, "CatOther")]     // CATEGORY_ACCESSIBILITY
    [InlineData(-1, "CatOther")]    // CATEGORY_UNDEFINED
    [InlineData(99, "CatOther")]    // future categories
    [InlineData(null, "CatOther")]  // Android < 8
    public void KeyFor_MapsAndroidCategory(int? category, string expected)
    {
        Assert.Equal(expected, AppCategories.KeyFor(category, isGame: false));
    }

    [Theory]
    [InlineData(null)]
    [InlineData(4)]
    [InlineData(-1)]
    public void KeyFor_GameFlag_WinsOverCategory(int? category)
    {
        Assert.Equal("CatGames", AppCategories.KeyFor(category, isGame: true));
    }

    [Fact]
    public void Other_IsTheFallbackKey()
    {
        Assert.Equal("CatOther", AppCategories.Other);
    }

    [Theory]
    [InlineData("CatGames", true)]
    [InlineData("CatSocial", true)]
    [InlineData("CatAudio", false)]
    [InlineData("CatVideo", false)]
    [InlineData("CatImage", false)]
    [InlineData("CatNews", false)]
    [InlineData("CatMaps", false)]
    [InlineData("CatProductivity", false)]
    [InlineData("CatOther", false)]
    [InlineData("", false)]
    public void IsDefaultLimited_OnlyGamesAndSocial(string key, bool expected)
    {
        Assert.Equal(expected, AppCategories.IsDefaultLimited(key));
    }

    [Fact]
    public void EveryCategoryKey_HasATranslation()
    {
        var keys = Enumerable.Range(-1, 10).Select(c => AppCategories.KeyFor(c, false)).Distinct();

        foreach (var key in keys)
            Assert.NotEqual(key, FocusApp.Localization.Strings.Get(key));
    }
}
