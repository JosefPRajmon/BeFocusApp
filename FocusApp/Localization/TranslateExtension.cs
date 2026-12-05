namespace FocusApp.Localization;

/// <summary>
/// XAML markup extension for localized text, e.g. <c>Text="{loc:Translate BtnRules}"</c>.
/// </summary>
[ContentProperty(nameof(Key))]
public class TranslateExtension : IMarkupExtension<string>
{
    /// <summary>Resource key in <c>AppResources.resx</c>.</summary>
    public string Key { get; set; } = "";

    public string ProvideValue(IServiceProvider serviceProvider) => Strings.Get(Key);

    object IMarkupExtension.ProvideValue(IServiceProvider serviceProvider) => ProvideValue(serviceProvider);
}
