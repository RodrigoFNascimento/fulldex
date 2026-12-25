using System.Globalization;
using System.Xml.Linq;
using FullDex.Application;
using FullDex.Desktop.Resources;
using FullDex.Domain;
using NSubstitute;
using Xunit;

namespace FullDex.Desktop.Tests.Unit;

/// <summary>
/// Verifies the welcome screen's save cards, its top bar, and the overlay shown while a file is dragged over the window.
/// </summary>
public sealed class WelcomeScreenViewTests
{
    private static readonly XNamespace Xaml = "http://schemas.microsoft.com/winfx/2006/xaml";

    /// <summary>
    /// Verifies that only candidates that read as supported saves are listed, newest first, with their platform and
    /// game.
    /// </summary>
    [Fact]
    public async Task Found_saves_lists_supported_saves_only()
    {
        // Arrange
        var locator = Substitute.For<ISaveFileLocator>();
        locator.FindCandidates(Arg.Any<CancellationToken>()).Returns(
        [
            new SaveFileCandidate(Path.Combine("saves", "Pokemon Emerald.srm"), "RetroArch", new DateTime(2025, 3, 1)),
            new SaveFileCandidate(Path.Combine("saves", "Other Game.srm"), "RetroArch", new DateTime(2025, 2, 1)),
            new SaveFileCandidate(Path.Combine("sdmc", "main"), "Citra", new DateTime(2025, 1, 1))
        ]);
        var foundSaves = new FoundSavesViewModel();

        // Act
        await foundSaves.FindAsync(
            [],
            locator,
            (path, _) => Task.FromResult<SaveFileReadResult?>(path.Contains("Other", StringComparison.Ordinal)
                ? null
                : CreateResult(path.EndsWith(".srm", StringComparison.Ordinal) ? SaveFileKind.GameBoyAdvance : SaveFileKind.Nintendo3ds)),
            TestContext.Current.CancellationToken);

        // Assert
        Assert.True(foundSaves.HasSaves);
        Assert.Equal(["RetroArch", "Citra"], foundSaves.Saves.Select(save => save.Source));
        Assert.Equal(["GBA", "3DS"], foundSaves.Saves.Select(save => save.PlatformLabel));
        Assert.Equal("Pokemon Emerald.srm", foundSaves.Saves[0].FileName);
        Assert.Equal(
            string.Format(CultureInfo.CurrentCulture, UiText.GameEitherFormat, UiText.Get("GameFireRed"), UiText.Get("GameLeafGreen")),
            foundSaves.Saves[0].Game);
    }

    /// <summary>
    /// Verifies that the top bar shows the save button and navigation only once a save is open.
    /// </summary>
    [Fact]
    public void Top_bar_shows_only_the_title_and_settings_until_a_save_is_open()
    {
        // Arrange
        var document = ViewMarkup.Load("MainWindow.axaml");

        // Act
        var saveButton = FindByName(document, "SaveButton");
        var navigation = document.Descendants()
            .Single(element => element.Name.LocalName == "StackPanel" && (string?)element.Attribute("Classes") == "navigation");

        // Assert
        Assert.Equal("{Binding HasProgress}", (string?)saveButton.Attribute("IsVisible"));
        Assert.Equal("{Binding HasNavigation}", (string?)navigation.Attribute("IsVisible"));
    }

    /// <summary>
    /// Verifies that the drop overlay covers the whole window without taking the pointer away from the drag.
    /// </summary>
    [Fact]
    public void Drop_overlay_covers_the_window_without_taking_the_pointer()
    {
        // Arrange
        var document = ViewMarkup.Load("MainWindow.axaml");

        // Act
        var overlay = FindByName(document, "DropOverlay");
        var window = document.Root!;

        // Assert
        Assert.Equal("Panel", overlay.Parent!.Name.LocalName);
        Assert.Equal("LayoutTransformControl", overlay.Parent.Parent!.Name.LocalName);
        Assert.Equal(window, overlay.Parent.Parent.Parent);
        Assert.Equal("False", (string?)overlay.Attribute("IsHitTestVisible"));
        Assert.Equal("False", (string?)overlay.Attribute("IsVisible"));
        Assert.Equal("Window_OnDragOver", (string?)window.Attribute(XName.Get("DragDrop.DragEnter")));
        Assert.Equal("Window_OnDragLeave", (string?)window.Attribute(XName.Get("DragDrop.DragLeave")));
    }

    private static XElement FindByName(XDocument document, string name) =>
        document.Descendants().Single(element => (string?)element.Attribute(Xaml + "Name") == name);

    private static SaveFileReadResult CreateResult(SaveFileKind kind) => new(
        kind,
        new PokedexProgress(0, 0, 386, new HashSet<int>(), new HashSet<int>()),
        GameFamily.FireRedLeafGreen);
}
