namespace FocusApp.Services;

/// <summary>
/// Maps Android app categories to resource keys of the automatic groups and decides
/// which categories are limited by default. Platform-independent.
/// </summary>
public static class AppCategories
{
    /// <summary>Resource key of the fallback group for apps without a known category.</summary>
    public const string Other = "CatOther";

    /// <summary>
    /// Resource key for an app's category.
    /// </summary>
    /// <param name="category">Value of <c>ApplicationInfo.CATEGORY_*</c>, or <c>null</c> when unknown (Android &lt; 8).</param>
    /// <param name="isGame">The legacy <c>FLAG_IS_GAME</c> manifest flag; wins over <paramref name="category"/>.</param>
    public static string KeyFor(int? category, bool isGame)
    {
        if (isGame) return "CatGames";

        return category switch
        {
            0 => "CatGames",
            1 => "CatAudio",
            2 => "CatVideo",
            3 => "CatImage",
            4 => "CatSocial",
            5 => "CatNews",
            6 => "CatMaps",
            7 => "CatProductivity",
            _ => Other   // null, -1 = undefined, 8 = accessibility
        };
    }

    /// <summary>By default only games and social apps are limited.</summary>
    public static bool IsDefaultLimited(string categoryKey) => categoryKey is "CatGames" or "CatSocial";
}
