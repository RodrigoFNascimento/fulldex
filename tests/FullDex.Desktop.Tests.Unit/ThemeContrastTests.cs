using System.Globalization;
using System.Xml.Linq;
using Xunit;

namespace FullDex.Desktop.Tests.Unit;

/// <summary>
/// Verifies that the theme's text colors are readable on the surfaces the views put them on.
/// </summary>
public sealed class ThemeContrastTests
{
    /// <summary>
    /// The least contrast that WCAG 2 level AA accepts for text of a normal size.
    /// </summary>
    private const double MinimumTextContrast = 4.5;

    private static readonly XNamespace XamlNamespace = "http://schemas.microsoft.com/winfx/2006/xaml";

    /// <summary>
    /// Gets each theme with a text token and a surface token that the views use together.
    /// </summary>
    public static TheoryData<string, string, string> TextOnSurfaces
    {
        get
        {
            (string Text, string[] Surfaces)[] pairs =
            [
                ("Text", ["Screen", "Surface", "Row", "Hover"]),
                ("Text2", ["Screen", "Surface", "Row", "Hover"]),
                ("Text3", ["Screen", "Surface", "Row", "Hover"]),
                ("Gold", ["Surface", "Row", "Hover"]),
                ("OnAccent", ["Accent", "Shell", "Ink"]),
                ("OnInkMuted", ["Ink"]),
                ("OnInkGold", ["Ink"]),
                ("OnGold", ["Gold"])
            ];
            var data = new TheoryData<string, string, string>();
            foreach (var theme in new[] { "Light", "Dark" })
            {
                foreach (var (text, surfaces) in pairs)
                {
                    foreach (var surface in surfaces)
                    {
                        data.Add(theme, text, surface);
                    }
                }
            }

            return data;
        }
    }

    /// <summary>
    /// Verifies that text has enough contrast with the surface behind it.
    /// </summary>
    /// <param name="theme">The theme to check.</param>
    /// <param name="text">The text color's token, without the prefix and suffix that all tokens share.</param>
    /// <param name="surface">The surface color's token, without the prefix and suffix that all tokens share.</param>
    [Theory]
    [MemberData(nameof(TextOnSurfaces))]
    public void Text_has_enough_contrast_with_its_surface(string theme, string text, string surface)
    {
        // Arrange
        var colors = LoadColors(theme);

        // Act
        var contrast = GetContrast(colors[$"Pokedex{text}Brush"], colors[$"Pokedex{surface}Brush"]);

        // Assert
        Assert.True(
            contrast >= MinimumTextContrast,
            $"{text} on {surface} in the {theme} theme has a contrast of {contrast:F2}:1.");
    }

    /// <summary>
    /// Verifies that the white text of the type badges has enough contrast with every type's color.
    /// </summary>
    [Fact]
    public void White_text_has_enough_contrast_with_every_type_badge()
    {
        // Arrange
        var typeColors = LoadTheme().Descendants()
            .Where(element => GetKey(element)?.StartsWith("PokedexType", StringComparison.Ordinal) == true)
            .ToDictionary(element => GetKey(element)!, element => (string)element.Attribute("Color")!);

        // Act
        var unreadable = typeColors.Where(color => GetContrast("#FFFFFF", color.Value) < MinimumTextContrast);

        // Assert
        Assert.Equal(18, typeColors.Count);
        Assert.Empty(unreadable);
    }

    /// <summary>
    /// Verifies that entries not seen or not owned fade only their pictures, so that their text stays readable.
    /// </summary>
    [Fact]
    public void Only_pictures_are_faded_for_species_not_seen_or_not_owned()
    {
        // Arrange
        var dimmingSelectors = LoadTheme().Descendants()
            .Where(element => element.Name.LocalName == "Setter" && (string?)element.Attribute("Property") == "Opacity")
            .SelectMany(setter => ((string)setter.Parent!.Attribute("Selector")!).Split(','))
            .Where(selector => selector.Contains(".notSeen", StringComparison.Ordinal)
                || selector.Contains(".notOwned", StringComparison.Ordinal))
            .ToArray();

        // Act
        var targets = dimmingSelectors.Select(selector => selector.Trim().Split(' ')[^1]);

        // Assert
        Assert.NotEmpty(dimmingSelectors);
        Assert.All(targets, target => Assert.Contains(target, new[] { "Image.revealedUnseen", "Panel.dim" }));
    }

    private static Dictionary<string, string> LoadColors(string theme) =>
        LoadTheme().Descendants()
            .Single(element => element.Name.LocalName == "ResourceDictionary" && GetKey(element) == theme)
            .Elements()
            .Where(element => element.Name.LocalName == "SolidColorBrush")
            .ToDictionary(element => GetKey(element)!, element => (string)element.Attribute("Color")!);

    private static XDocument LoadTheme() =>
        XDocument.Load(Path.Combine(AppContext.BaseDirectory, "TestAssets", "PokedexTheme.axaml"));

    private static string? GetKey(XElement element) => (string?)element.Attribute(XamlNamespace + "Key");

    private static double GetContrast(string first, string second)
    {
        var luminances = new[] { GetLuminance(first), GetLuminance(second) };
        return (luminances.Max() + 0.05) / (luminances.Min() + 0.05);
    }

    // The relative luminance that WCAG 2 defines for an opaque #RRGGBB color.
    private static double GetLuminance(string color)
    {
        Assert.Matches("^#[0-9A-Fa-f]{6}$", color);
        return (0.2126 * GetChannel(1)) + (0.7152 * GetChannel(3)) + (0.0722 * GetChannel(5));

        double GetChannel(int start)
        {
            var value = int.Parse(color.AsSpan(start, 2), NumberStyles.HexNumber, CultureInfo.InvariantCulture) / 255.0;
            return value <= 0.04045 ? value / 12.92 : Math.Pow((value + 0.055) / 1.055, 2.4);
        }
    }
}
