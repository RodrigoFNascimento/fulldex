using System.Text.RegularExpressions;
using System.Xml.Linq;
using FullDex.Application;
using NSubstitute;
using Xunit;

namespace FullDex.Desktop.Tests.Unit;

/// <summary>
/// Verifies that every color is a theme token with a light and a dark value, and that the theme choice is remembered.
/// </summary>
public sealed partial class ThemeTokenTests
{
    private static readonly XNamespace XamlNamespace = "http://schemas.microsoft.com/winfx/2006/xaml";

    private static readonly HashSet<string> ColorProperties =
    [
        "Background", "Foreground", "Fill", "Stroke", "BorderBrush", "Brush", "Color",
        "CaretBrush", "SelectionBrush", "SelectionForegroundBrush"
    ];

    /// <summary>
    /// Gets the names of every view's markup file and the theme's.
    /// </summary>
    public static TheoryData<string> MarkupFileNames => [.. ViewMarkup.GetFileNames(), "PokedexTheme.axaml"];

    /// <summary>
    /// Verifies that the light and dark themes define the same tokens.
    /// </summary>
    [Fact]
    public void Light_and_dark_themes_define_the_same_tokens()
    {
        // Arrange
        var theme = LoadMarkup("PokedexTheme.axaml");

        // Act
        var light = GetThemeKeys(theme, "Light");
        var dark = GetThemeKeys(theme, "Dark");

        // Assert
        Assert.NotEmpty(light);
        Assert.Equal(light, dark);
    }

    /// <summary>
    /// Verifies that the views and the theme's styles use colors only through dynamic resources.
    /// </summary>
    /// <param name="fileName">The markup file to check.</param>
    [Theory]
    [MemberData(nameof(MarkupFileNames))]
    public void Views_use_colors_only_through_dynamic_resources(string fileName)
    {
        // Arrange
        var document = LoadMarkup(fileName);
        var resources = document.Descendants()
            .Where(element => element.Name.LocalName is "Styles.Resources")
            .SelectMany(element => element.Descendants())
            .Where(element => element.Name.LocalName is "SolidColorBrush" or "DrawingBrush" or "DropShadowEffect"
                || element.Ancestors().Any(ancestor => ancestor.Name.LocalName == "DrawingBrush"))
            .ToHashSet();

        // Act
        var literalColors = document.Descendants()
            .Where(element => !resources.Contains(element))
            .SelectMany(element => element.Attributes()
                .Where(attribute => IsColorValue(element, attribute) && !IsAllowedColorValue(attribute.Value))
                .Select(attribute => $"{element.Name.LocalName}.{attribute.Name.LocalName}={attribute.Value}"))
            .ToArray();

        // Assert
        Assert.Empty(literalColors);
    }

    /// <summary>
    /// Verifies that no focus ring is clipped to its control. The rings lie outside their controls, so a clipped one
    /// doesn't show, although the control says that it has keyboard focus.
    /// </summary>
    [Fact]
    public void Focus_rings_are_not_clipped_to_their_controls()
    {
        // Arrange
        var theme = LoadMarkup("PokedexTheme.axaml");

        // Act
        var clipping = theme.Descendants()
            .Where(element => element.Name.LocalName == "FocusAdornerTemplate")
            .Select(template => (string?)template.Elements().Single().Attribute("AdornerLayer.IsClipEnabled"))
            .ToArray();

        // Assert
        Assert.NotEmpty(clipping);
        Assert.All(clipping, value => Assert.Equal("False", value));
    }

    /// <summary>
    /// Verifies that every dynamic resource the views use is defined in the theme.
    /// </summary>
    [Fact]
    public void Dynamic_resources_name_defined_tokens()
    {
        // Arrange
        var theme = LoadMarkup("PokedexTheme.axaml");
        var defined = theme.Descendants()
            .Select(element => (string?)element.Attribute(XamlNamespace + "Key"))
            .OfType<string>()
            .ToHashSet(StringComparer.Ordinal);
        var markup = string.Concat(MarkupFileNames.Select(row => File.ReadAllText(AssetPath(row.Data))));

        // Act
        var undefined = DynamicResourcePattern().Matches(markup)
            .Select(match => match.Groups["key"].Value)
            .Where(key => !defined.Contains(key))
            .Distinct()
            .ToArray();

        // Assert
        Assert.Empty(undefined);
    }

    /// <summary>
    /// Verifies that the system theme is chosen when no theme is saved.
    /// </summary>
    [Fact]
    public void System_theme_is_chosen_when_no_theme_is_saved()
    {
        // Arrange
        var nameProvider = Substitute.For<ISpeciesNameProvider>();

        // Act
        var viewModel = new MainWindowViewModel(nameProvider);

        // Assert
        Assert.Equal(AppTheme.System, viewModel.Theme);
        Assert.Equal([AppTheme.System, AppTheme.Light, AppTheme.Dark], viewModel.Themes.Select(option => option.Value));
        Assert.Same(viewModel.Themes[0], viewModel.SelectedTheme);
    }

    /// <summary>
    /// Verifies that the saved theme is restored.
    /// </summary>
    [Fact]
    public void Saved_theme_is_restored()
    {
        // Arrange
        var nameProvider = Substitute.For<ISpeciesNameProvider>();
        var preferencesStore = Substitute.For<IUserPreferencesStore>();
        preferencesStore.Load().Returns(new UserPreferences(ShowUnseenSpecies: false, Theme: AppTheme.Dark));

        // Act
        var viewModel = new MainWindowViewModel(nameProvider, preferencesStore: preferencesStore);

        // Assert
        Assert.Equal(AppTheme.Dark, viewModel.Theme);
        Assert.Equal(AppTheme.Dark, viewModel.SelectedTheme?.Value);
    }

    /// <summary>
    /// Verifies that choosing a theme saves it with the other options and announces the change.
    /// </summary>
    [Fact]
    public void Choosing_a_theme_saves_it()
    {
        // Arrange
        var nameProvider = Substitute.For<ISpeciesNameProvider>();
        var preferencesStore = Substitute.For<IUserPreferencesStore>();
        preferencesStore.Load().Returns(new UserPreferences(ShowUnseenSpecies: true));
        var viewModel = new MainWindowViewModel(nameProvider, preferencesStore: preferencesStore);
        var changed = new List<string?>();
        viewModel.PropertyChanged += (_, args) => changed.Add(args.PropertyName);

        // Act
        viewModel.SelectedTheme = viewModel.Themes[1];

        // Assert
        Assert.Equal(AppTheme.Light, viewModel.Theme);
        Assert.Contains(nameof(MainWindowViewModel.Theme), changed);
        preferencesStore.Received(1).Save(new UserPreferences(ShowUnseenSpecies: true, Theme: AppTheme.Light));
    }

    /// <summary>
    /// Verifies that clearing the theme choice keeps the current theme without saving.
    /// </summary>
    [Fact]
    public void Clearing_the_theme_choice_keeps_the_theme()
    {
        // Arrange
        var nameProvider = Substitute.For<ISpeciesNameProvider>();
        var preferencesStore = Substitute.For<IUserPreferencesStore>();
        preferencesStore.Load().Returns(new UserPreferences(ShowUnseenSpecies: false, Theme: AppTheme.Light));
        var viewModel = new MainWindowViewModel(nameProvider, preferencesStore: preferencesStore);

        // Act
        viewModel.SelectedTheme = null;

        // Assert
        Assert.Equal(AppTheme.Light, viewModel.Theme);
        preferencesStore.DidNotReceive().Save(Arg.Any<UserPreferences>());
    }

    private static bool IsColorValue(XElement element, XAttribute attribute) =>
        element.Name.LocalName == "Setter"
            ? attribute.Name.LocalName == "Value" && ColorProperties.Contains((string?)element.Attribute("Property") ?? string.Empty)
            : ColorProperties.Contains(attribute.Name.LocalName);

    private static bool IsAllowedColorValue(string value) =>
        value.StartsWith("{DynamicResource ", StringComparison.Ordinal)
        || value.StartsWith("{Binding", StringComparison.Ordinal)
        || value.StartsWith("{TemplateBinding", StringComparison.Ordinal)
        || value == "Transparent";

    private static string[] GetThemeKeys(XDocument theme, string variant) =>
        theme.Descendants()
            .Where(element => element.Name.LocalName == "ResourceDictionary"
                && (string?)element.Attribute(XamlNamespace + "Key") == variant)
            .Elements()
            .Select(element => (string?)element.Attribute(XamlNamespace + "Key"))
            .OfType<string>()
            .Order(StringComparer.Ordinal)
            .ToArray();

    private static XDocument LoadMarkup(string fileName) => XDocument.Load(AssetPath(fileName));

    private static string AssetPath(string fileName) => fileName == "PokedexTheme.axaml"
        ? Path.Combine(AppContext.BaseDirectory, "TestAssets", fileName)
        : ViewMarkup.GetPath(fileName);

    [GeneratedRegex(@"\{DynamicResource (?<key>[A-Za-z0-9]+)\}")]
    private static partial Regex DynamicResourcePattern();
}
