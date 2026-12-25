using System.Globalization;
using System.Resources;
using System.Xml.Linq;
using FullDex.Application;
using FullDex.Desktop.Resources;
using Xunit;

namespace FullDex.Desktop.Tests.Unit;

/// <summary>
/// Verifies desktop accessibility, localization, and packaging contracts.
/// </summary>
public sealed class DesktopQualityChecks
{
    /// <summary>
    /// Verifies interactive controls expose accessible names.
    /// </summary>
    [Fact]
    public void Interactive_controls_have_accessible_names()
    {
        // Arrange
        var document = ViewMarkup.LoadAll();
        var controls = document.Descendants()
            // The content of a detail tab takes focus too, so that the keyboard can scroll it.
            .Where(element => element.Name.LocalName is "Button" or "ListBox" || (string?)element.Attribute("Classes") == "tabContent")
            .ToArray();

        // Act
        var names = controls
            .Select(control => control.Attributes().FirstOrDefault(attribute =>
                attribute.Name.LocalName.EndsWith(".Name", StringComparison.Ordinal)
                && attribute.Name.NamespaceName.Contains("Avalonia"))?.Value)
            .ToArray();

        // Assert
        Assert.NotEmpty(controls);
        // A bound name, such as an evolution stage's, is built from localized resources in the view model.
        Assert.All(names, name => Assert.True(
            name is not null && (name.StartsWith("{x:Static", StringComparison.Ordinal) || name.StartsWith("{Binding", StringComparison.Ordinal)),
            $"Accessible name '{name}' is neither a localized resource nor a binding."));
    }

    /// <summary>
    /// Verifies visible XAML text is supplied by bindings or resources.
    /// </summary>
    [Fact]
    public void Visible_xaml_text_is_localizable()
    {
        // Arrange
        var document = ViewMarkup.LoadAll();
        var textAttributes = document.Descendants()
            .SelectMany(element => element.Attributes())
            .Where(attribute => attribute.Name.LocalName is "Text" or "Content" or "Title")
            .Select(attribute => attribute.Value)
            .Where(value => !string.IsNullOrWhiteSpace(value))
            .ToArray();

        // Act
        var literalValues = textAttributes
            .Where(value => !value.StartsWith("{Binding", StringComparison.Ordinal)
                && !value.StartsWith("{x:Static", StringComparison.Ordinal))
            .ToArray();

        // Assert
        Assert.Empty(literalValues);
    }

    /// <summary>
    /// Verifies Tab moves from the search bar to the species list, then to the detail tabs and their content.
    /// </summary>
    [Fact]
    public void Tab_order_follows_search_list_and_detail_panel()
    {
        // Arrange
        var document = ViewMarkup.Load("PokedexView.axaml");
        var namedElements = document.Descendants()
            .Select(element => element.Attributes().FirstOrDefault(attribute => attribute.Name.LocalName == "Name")?.Value)
            .Where(name => name is not null)
            .ToList();

        // Act
        var searchIndex = namedElements.IndexOf("SearchBox");
        var listIndex = namedElements.IndexOf("SpeciesList");
        var tabsIndex = namedElements.IndexOf("DetailTabList");

        // Assert
        Assert.True(searchIndex >= 0 && listIndex > searchIndex && tabsIndex > listIndex);
    }

    /// <summary>
    /// Verifies every detail tab's content, the Collection panel, and the help texts can take keyboard focus, so they can be
    /// scrolled with the keyboard.
    /// </summary>
    [Fact]
    public void Detail_tab_content_scrolls_with_the_keyboard()
    {
        // Arrange
        var document = ViewMarkup.LoadAll();

        // Act
        // The Planner's goal column and the welcome screen scroll by themselves: their goals and save cards take focus, and
        // a focused one scrolls into view.
        var scrollViewers = document.Descendants()
            .Where(element => element.Name.LocalName is "ScrollViewer" or "ReadablePane" && (string?)element.Attribute("Classes") is not ("goalColumn" or "welcomeScroll"))
            .Select(element => (string?)element.Attribute("Classes"))
            .ToArray();

        // Assert
        Assert.Equal(9, scrollViewers.Length);
        Assert.All(scrollViewers, classes => Assert.Equal("tabContent", classes));
    }

    /// <summary>
    /// Verifies no information is shown only in a tooltip, which keyboard and touch users can't open.
    /// </summary>
    [Fact]
    public void Information_does_not_depend_on_tooltips()
    {
        // Arrange
        var document = ViewMarkup.LoadAll();

        // Act
        var tooltips = document.Descendants()
            .Where(element => element.Name.LocalName.StartsWith("ToolTip", StringComparison.Ordinal)
                || element.Attributes().Any(attribute => attribute.Name.LocalName.StartsWith("ToolTip.", StringComparison.Ordinal)))
            .ToArray();

        // Assert
        Assert.Empty(tooltips);
    }

    /// <summary>
    /// Verifies no menu is filled while it opens, because Avalonia sizes it before the new items are measured.
    /// </summary>
    [Fact]
    public void Menus_are_not_filled_while_they_open()
    {
        // Arrange
        var document = ViewMarkup.LoadAll();

        // Act
        var filledWhileOpening = document.Descendants()
            .Where(element => element.Name.LocalName == "MenuFlyout" && element.Attribute("Opening") is not null)
            .ToArray();

        // Assert
        Assert.Empty(filledWhileOpening);
    }

    /// <summary>
    /// Verifies the neutral and Spanish resource values are available.
    /// </summary>
    [Fact]
    public void Localization_resources_provide_neutral_and_spanish_values()
    {
        // Arrange
        var originalCulture = CultureInfo.CurrentUICulture;

        // Act
        CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo("es");
        var spanishHeading = UiText.AppHeading;
        CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo("en-US");
        var neutralHeading = UiText.AppHeading;
        CultureInfo.CurrentUICulture = originalCulture;

        // Assert
        Assert.NotEqual(neutralHeading, spanishHeading);
        Assert.Contains("Pokédex", neutralHeading, StringComparison.Ordinal);
        Assert.Contains("Pokédex", spanishHeading, StringComparison.Ordinal);
    }

    /// <summary>
    /// Verifies every evolution trigger, encounter method, and encounter condition has neutral and Spanish text.
    /// </summary>
    [Fact]
    public void Reference_data_values_have_neutral_and_spanish_text()
    {
        // Arrange
        var keys = Enum.GetNames<EvolutionTrigger>().Select(name => $"Evolution{name}")
            .Concat(Enum.GetNames<EncounterMethod>().Select(name => $"Encounter{name}"))
            .Concat(Enum.GetNames<EncounterCondition>().Select(name => $"EncounterCondition{name}"))
            .ToArray();
        var resources = new ResourceManager("FullDex.Desktop.Resources.UiText", typeof(UiText).Assembly);
        var neutral = resources.GetResourceSet(CultureInfo.InvariantCulture, createIfNotExists: true, tryParents: false)!;
        var spanish = resources.GetResourceSet(CultureInfo.GetCultureInfo("es"), createIfNotExists: true, tryParents: false)!;

        // Act
        var missing = keys
            .Where(key => string.IsNullOrEmpty(neutral.GetString(key)) || string.IsNullOrEmpty(spanish.GetString(key)))
            .ToArray();

        // Assert
        Assert.Empty(missing);
    }

    /// <summary>
    /// Verifies desktop publishing declares supported runtime identifiers.
    /// </summary>
    [Fact]
    public void Desktop_project_declares_platform_packaging_settings()
    {
        // Arrange
        var project = XDocument.Load(Path.Combine(
            AppContext.BaseDirectory,
            "TestAssets",
            "FullDex.Desktop.csproj"));
        var properties = project.Descendants("PropertyGroup").Elements().ToDictionary(
            element => element.Name.LocalName,
            element => element.Value,
            StringComparer.Ordinal);

        // Act
        var runtimeIdentifiers = properties["RuntimeIdentifiers"].Split(';', StringSplitOptions.RemoveEmptyEntries);

        // Assert
        Assert.Equal(["win-x64", "linux-x64", "osx-x64"], runtimeIdentifiers);
        Assert.Equal("true", properties["PublishSingleFile"], ignoreCase: true);
        Assert.Equal("false", properties["SelfContained"], ignoreCase: true);
    }

    /// <summary>
    /// Verifies desktop publishing ships the license texts and third-party notices.
    /// </summary>
    [Fact]
    public void Desktop_project_publishes_license_notices()
    {
        // Arrange
        var project = XDocument.Load(Path.Combine(
            AppContext.BaseDirectory,
            "TestAssets",
            "FullDex.Desktop.csproj"));

        // Act
        var publishedFiles = project.Descendants("None")
            .Where(element => (string?)element.Attribute("CopyToPublishDirectory") == "PreserveNewest"
                && (string?)element.Attribute("ExcludeFromSingleFile") == "true")
            .SelectMany(element => ((string?)element.Attribute("Include") ?? string.Empty)
                .Split(';', StringSplitOptions.RemoveEmptyEntries))
            .Select(path => path.Replace('\\', '/'))
            .ToArray();

        // Assert
        Assert.Contains("../../LICENSE", publishedFiles);
        Assert.Contains("../../THIRD-PARTY-NOTICES.md", publishedFiles);
        Assert.Contains("../../licenses/GPL-3.0.txt", publishedFiles);
    }
}
