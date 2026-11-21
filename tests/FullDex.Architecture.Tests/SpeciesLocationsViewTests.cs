using System.Globalization;
using FullDex.Application;
using FullDex.Desktop;
using FullDex.Desktop.Resources;
using FullDex.Domain;
using NSubstitute;
using Xunit;

namespace FullDex.Architecture.Tests;

/// <summary>
/// Verifies the areas shown in the Area tab of the selected species.
/// </summary>
public sealed class SpeciesLocationsViewTests
{
    /// <summary>Verifies that each row names the area, method, levels, and the games that have it.</summary>
    [Fact]
    public void Rows_describe_area_method_levels_and_games()
    {
        // Arrange
        SpeciesLocation[] locations =
        [
            new("Viridian Forest", EncounterMethod.Walking, 3, 5, [], 126),
            new("Route 4", EncounterMethod.Walking, 6, 6, ["FireRed"], 104)
        ];

        // Act
        var viewModel = SpeciesLocationsViewModel.FromLocations(locations, CultureInfo.InvariantCulture);

        // Assert
        Assert.Equal(
            [
                new SpeciesLocationRow("Viridian Forest", UiText.Get("EncounterWalking"), string.Format(CultureInfo.InvariantCulture, UiText.LevelRangeFormat, 3, 5), string.Empty),
                new SpeciesLocationRow("Route 4", UiText.Get("EncounterWalking"), string.Format(CultureInfo.InvariantCulture, UiText.LevelFormat, 6), "FireRed")
            ],
            viewModel.Rows);
        Assert.False(viewModel.IsNotFound);
    }

    /// <summary>Verifies that the region map highlights the lines and stops where the species is found.</summary>
    [Fact]
    public void Map_highlights_the_species_locations()
    {
        // Arrange
        SpeciesLocation[] locations = [new("Route 4", EncounterMethod.Walking, 6, 6, [], 17)];
        var route = new RegionMapLine([17], [new MapPoint(0, 0), new MapPoint(0, 10)], false);
        var town = new RegionMapStop([8], new MapPoint(0, 10), true);
        var regionMap = new RegionMap(10, 10, [route], [town]);

        // Act
        var viewModel = SpeciesLocationsViewModel.FromLocations(locations, CultureInfo.InvariantCulture, regionMap);

        // Assert
        Assert.True(viewModel.HasMap);
        Assert.True(viewModel.Map!.IsHighlighted(route.LocationIds));
        Assert.False(viewModel.Map.IsHighlighted(town.LocationIds));
    }

    /// <summary>Verifies that a caught species shows the Area tab, with a note when it can't be found in the game.</summary>
    [Fact]
    public void Species_not_found_shows_area_tab_with_note()
    {
        // Arrange
        var gameDataProvider = Substitute.For<ISpeciesGameDataProvider>();
        gameDataProvider.GetLocations(2, RegionalPokedex.OriginalUnova, Arg.Any<string>()).Returns([]);
        var viewModel = new MainWindowViewModel(Substitute.For<ISpeciesNameProvider>(), gameDataProvider: gameDataProvider);
        var progress = new PokedexProgress(1, 1, 3, new HashSet<int> { 2 }, new HashSet<int> { 2 });
        viewModel.ShowProgress(new SaveFileReadResult(SaveFileKind.NintendoDs, progress, RegionalPokedex.OriginalUnova));

        // Act
        viewModel.SelectedSpecies = viewModel.Species.Single(row => row.SpeciesId == 2);

        // Assert
        Assert.Contains(viewModel.DetailTabs, option => option.Tab == SpeciesDetailTab.Area);
        Assert.True(viewModel.SelectedSpeciesLocations!.IsNotFound);
    }

    /// <summary>Verifies that the Area tab asks for the encounters of the save's single game when the save records it.</summary>
    [Fact]
    public void Area_tab_uses_the_save_game()
    {
        // Arrange
        var gameDataProvider = Substitute.For<ISpeciesGameDataProvider>();
        gameDataProvider.GetLocations(Arg.Any<int>(), Arg.Any<RegionalPokedex>(), Arg.Any<string>(), Arg.Any<SaveGame?>()).Returns([]);
        var viewModel = new MainWindowViewModel(Substitute.For<ISpeciesNameProvider>(), gameDataProvider: gameDataProvider);
        var progress = new PokedexProgress(1, 1, 3, new HashSet<int> { 2 }, new HashSet<int> { 2 });
        viewModel.ShowProgress(new SaveFileReadResult(SaveFileKind.NintendoDs, progress, RegionalPokedex.UpdatedUnova, SaveGame.White2));

        // Act
        viewModel.SelectedSpecies = viewModel.Species.Single(row => row.SpeciesId == 2);

        // Assert
        gameDataProvider.Received().GetLocations(2, RegionalPokedex.UpdatedUnova, Arg.Any<string>(), SaveGame.White2);
    }

    /// <summary>Verifies that a seen species hides the Area tab until "Show all species data" is on.</summary>
    [Fact]
    public void Seen_species_hides_area_tab()
    {
        // Arrange
        var gameDataProvider = Substitute.For<ISpeciesGameDataProvider>();
        gameDataProvider.GetLocations(Arg.Any<int>(), Arg.Any<RegionalPokedex>(), Arg.Any<string>()).Returns([]);
        var viewModel = new MainWindowViewModel(Substitute.For<ISpeciesNameProvider>(), gameDataProvider: gameDataProvider);
        var progress = new PokedexProgress(1, 0, 3, new HashSet<int> { 1 }, new HashSet<int>());
        viewModel.ShowProgress(new SaveFileReadResult(SaveFileKind.NintendoDs, progress, RegionalPokedex.OriginalUnova));
        var tabsWithOptionOff = viewModel.DetailTabs.Select(option => option.Tab).ToArray();

        // Act
        viewModel.ShowAllSpeciesData = true;

        // Assert
        Assert.DoesNotContain(SpeciesDetailTab.Area, tabsWithOptionOff);
        Assert.Contains(viewModel.DetailTabs, option => option.Tab == SpeciesDetailTab.Area);
    }
}
