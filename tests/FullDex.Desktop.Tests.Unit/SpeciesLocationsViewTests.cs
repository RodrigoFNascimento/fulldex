using System.Globalization;
using FullDex.Application;
using FullDex.Desktop.Resources;
using FullDex.Domain;
using NSubstitute;
using NSubstitute.ExceptionExtensions;
using Xunit;

namespace FullDex.Desktop.Tests.Unit;

/// <summary>
/// Verifies the areas shown in the Area tab of the selected species.
/// </summary>
public sealed class SpeciesLocationsViewTests
{
    /// <summary>
    /// Verifies that each row names the area, method, levels, and the games that have it.
    /// </summary>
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

    /// <summary>
    /// Verifies that the region map highlights the lines and stops where the species is found.
    /// </summary>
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

    /// <summary>
    /// Verifies that a caught species shows the Area tab, with a note when it can't be found in the game.
    /// </summary>
    [Fact]
    public async Task Species_not_found_shows_area_tab_with_note()
    {
        // Arrange
        var gameDataProvider = Substitute.For<ISpeciesGameDataProvider>();
        gameDataProvider.GetLocations(2, GameFamily.BlackWhite, Arg.Any<string>()).Returns([]);
        var viewModel = new MainWindowViewModel(Substitute.For<ISpeciesNameProvider>(), gameDataProvider: gameDataProvider);
        var progress = new PokedexProgress(1, 1, 3, new HashSet<int> { 2 }, new HashSet<int> { 2 });
        viewModel.ShowProgress(new SaveFileReadResult(SaveFileKind.NintendoDs, progress, GameFamily.BlackWhite));
        await viewModel.GameIndexApplied;

        // Act
        viewModel.SelectedSpecies = viewModel.Species.Single(row => row.SpeciesId == 2);
        viewModel.SelectedDetailTab = viewModel.DetailTabs.Single(option => option.Tab == SpeciesDetailTab.Area);

        // Assert
        Assert.True(viewModel.AreaTab.Locations!.IsNotFound);
    }

    /// <summary>
    /// Verifies that chances show the conditions they need, ranges, and separators between chances.
    /// </summary>
    [Fact]
    public void Chances_show_conditions_and_ranges()
    {
        // Arrange
        EncounterChance[] chances =
        [
            new(10, 10, [EncounterCondition.Morning, EncounterCondition.Day]),
            new(30, 30, [EncounterCondition.Night]),
            new(5, 8, [EncounterCondition.PokeRadar])
        ];

        // Act
        var text = SpeciesLocationsViewModel.FormatChances(chances, CultureInfo.InvariantCulture);

        // Assert
        var morningDay = $"{UiText.Get("EncounterConditionMorning")}, {UiText.Get("EncounterConditionDay")}";
        Assert.Equal(
            string.Join(
                " · ",
                string.Format(CultureInfo.InvariantCulture, UiText.ConditionChanceFormat, morningDay, string.Format(CultureInfo.InvariantCulture, UiText.PercentFormat, 10)),
                string.Format(CultureInfo.InvariantCulture, UiText.ConditionChanceFormat, UiText.Get("EncounterConditionNight"), string.Format(CultureInfo.InvariantCulture, UiText.PercentFormat, 30)),
                string.Format(CultureInfo.InvariantCulture, UiText.ConditionChanceFormat, UiText.Get("EncounterConditionPokeRadar"), string.Format(CultureInfo.InvariantCulture, UiText.PercentRangeFormat, 5, 8))),
            text);
    }

    /// <summary>
    /// Verifies that only the chance that depends on the clock and applies now is marked.
    /// </summary>
    [Fact]
    public void Chances_mark_the_one_that_applies_now()
    {
        // Arrange
        EncounterChance[] chances =
        [
            new(10, 10, [EncounterCondition.Morning, EncounterCondition.Day]),
            new(30, 30, [EncounterCondition.Night]),
            new(5, 5, [EncounterCondition.PokeRadar])
        ];
        var night = new EncounterMoment(EncounterCondition.Night, null, DayOfWeek.Monday);

        // Act
        var text = SpeciesLocationsViewModel.FormatChances(chances, CultureInfo.InvariantCulture, night);

        // Assert
        var culture = CultureInfo.InvariantCulture;
        var nightChance = string.Format(culture, UiText.ConditionChanceFormat, UiText.Get("EncounterConditionNight"), string.Format(culture, UiText.PercentFormat, 30));
        var parts = text.Split(" · ");
        Assert.Equal(string.Format(culture, UiText.ChanceNowFormat, nightChance), parts[1]);
        Assert.DoesNotContain(string.Format(culture, UiText.ChanceNowFormat, string.Empty).Trim(), parts[0], StringComparison.Ordinal);
        Assert.DoesNotContain(string.Format(culture, UiText.ChanceNowFormat, string.Empty).Trim(), parts[2], StringComparison.Ordinal);
    }

    /// <summary>
    /// Verifies that a row shows the chance of its own area and method, and announces it.
    /// </summary>
    [Fact]
    public void Row_shows_chance_of_its_area_and_method()
    {
        // Arrange
        SpeciesLocation[] locations =
        [
            new("Route 29", EncounterMethod.Walking, 2, 3, [], 177),
            new("Route 29", EncounterMethod.Headbutt, 2, 3, [], 177)
        ];
        var chances = new Dictionary<(int LocationId, EncounterMethod Method), IReadOnlyList<EncounterChance>>
        {
            [(177, EncounterMethod.Walking)] = [new EncounterChance(20, 20, [])]
        };

        // Act
        var viewModel = SpeciesLocationsViewModel.FromLocations(locations, CultureInfo.InvariantCulture, chances: chances);

        // Assert
        var percent = string.Format(CultureInfo.InvariantCulture, UiText.PercentFormat, 20);
        Assert.Equal(percent, viewModel.Rows[0].Chance);
        Assert.True(viewModel.Rows[0].HasChance);
        Assert.Contains(percent, viewModel.Rows[0].AccessibleName, StringComparison.Ordinal);
        Assert.False(viewModel.Rows[1].HasChance);
    }

    /// <summary>
    /// Verifies that chances load only once the Area tab is selected, for the save's single game.
    /// </summary>
    [Fact]
    public async Task Chances_load_when_area_tab_is_selected()
    {
        // Arrange
        var chanceProvider = Substitute.For<IEncounterChanceProvider>();
        IReadOnlyDictionary<(int LocationId, EncounterMethod Method), IReadOnlyList<EncounterChance>> chances =
            new Dictionary<(int LocationId, EncounterMethod Method), IReadOnlyList<EncounterChance>>
            {
                [(14, EncounterMethod.Walking)] = [new EncounterChance(20, 20, [])]
            };
        chanceProvider.GetChancesAsync(2, GameFamily.Black2White2, SaveGame.White2, Arg.Any<RegionalForm?>(), Arg.Any<CancellationToken>())
            .Returns(new ValueTask<IReadOnlyDictionary<(int LocationId, EncounterMethod Method), IReadOnlyList<EncounterChance>>>(chances));
        var viewModel = await CreateAreaViewModel(chanceProvider);
        var requestsBeforeSelecting = chanceProvider.ReceivedCalls().Count();

        // Act
        viewModel.SelectedDetailTab = viewModel.DetailTabs.Single(option => option.Tab == SpeciesDetailTab.Area);
        await viewModel.AreaChange;

        // Assert
        Assert.Equal(0, requestsBeforeSelecting);
        Assert.Equal(string.Format(CultureInfo.InvariantCulture, UiText.PercentFormat, 20), viewModel.AreaTab.Locations!.Rows[0].Chance);
    }

    /// <summary>
    /// Verifies that chances that can't be loaded leave the rows without them and show a status message.
    /// </summary>
    [Fact]
    public async Task Unavailable_chances_keep_rows_and_show_status()
    {
        // Arrange
        var chanceProvider = Substitute.For<IEncounterChanceProvider>();
        chanceProvider.GetChancesAsync(Arg.Any<int>(), Arg.Any<GameFamily>(), Arg.Any<SaveGame?>(), Arg.Any<RegionalForm?>(), Arg.Any<CancellationToken>())
            .ThrowsAsync(new EncounterChanceUnavailableException("offline"));
        var viewModel = await CreateAreaViewModel(chanceProvider);

        // Act
        viewModel.SelectedDetailTab = viewModel.DetailTabs.Single(option => option.Tab == SpeciesDetailTab.Area);
        await viewModel.AreaChange;

        // Assert
        Assert.Equal("Route 1", viewModel.AreaTab.Locations!.Rows[0].AreaName);
        Assert.False(viewModel.AreaTab.Locations.Rows[0].HasChance);
        Assert.Equal(UiText.EncounterChancesUnavailable, viewModel.StatusMessage);
    }

    /// <summary>
    /// Verifies that the Area tab asks for the encounters of the save's single game when the save records it.
    /// </summary>
    [Fact]
    public async Task Area_tab_asks_for_the_single_game_when_the_save_records_it()
    {
        // Arrange
        var gameDataProvider = Substitute.For<ISpeciesGameDataProvider>();
        gameDataProvider.GetLocations(Arg.Any<int>(), Arg.Any<GameFamily>(), Arg.Any<string>(), Arg.Any<SaveGame?>()).Returns([]);
        var viewModel = new MainWindowViewModel(Substitute.For<ISpeciesNameProvider>(), gameDataProvider: gameDataProvider);
        var progress = new PokedexProgress(1, 1, 3, new HashSet<int> { 2 }, new HashSet<int> { 2 });
        viewModel.ShowProgress(new SaveFileReadResult(SaveFileKind.NintendoDs, progress, GameFamily.Black2White2, SaveGame.White2));
        await viewModel.GameIndexApplied;

        // Act
        viewModel.SelectedSpecies = viewModel.Species.Single(row => row.SpeciesId == 2);

        // Assert
        gameDataProvider.Received().GetLocations(2, GameFamily.Black2White2, Arg.Any<string>(), SaveGame.White2);
    }

    /// <summary>
    /// Verifies that a seen species hides the Area tab until "Show all species data" is on.
    /// </summary>
    [Fact]
    public async Task Seen_species_hides_area_tab_without_all_species_data()
    {
        // Arrange
        var gameDataProvider = Substitute.For<ISpeciesGameDataProvider>();
        gameDataProvider.GetLocations(Arg.Any<int>(), Arg.Any<GameFamily>(), Arg.Any<string>()).Returns([]);
        var viewModel = new MainWindowViewModel(Substitute.For<ISpeciesNameProvider>(), gameDataProvider: gameDataProvider);
        var progress = new PokedexProgress(1, 0, 3, new HashSet<int> { 1 }, new HashSet<int>());
        viewModel.ShowProgress(new SaveFileReadResult(SaveFileKind.NintendoDs, progress, GameFamily.BlackWhite));
        await viewModel.GameIndexApplied;
        var tabsWithOptionOff = viewModel.DetailTabs.Select(option => option.Tab).ToArray();

        // Act
        viewModel.ShowAllSpeciesData = true;

        // Assert
        Assert.DoesNotContain(SpeciesDetailTab.Area, tabsWithOptionOff);
        Assert.Contains(viewModel.DetailTabs, option => option.Tab == SpeciesDetailTab.Area);
    }

    private static async Task<MainWindowViewModel> CreateAreaViewModel(IEncounterChanceProvider chanceProvider)
    {
        var gameDataProvider = Substitute.For<ISpeciesGameDataProvider>();
        gameDataProvider.GetLocations(2, GameFamily.Black2White2, Arg.Any<string>(), SaveGame.White2)
            .Returns([new SpeciesLocation("Route 1", EncounterMethod.Walking, 2, 4, [], 14)]);
        var viewModel = new MainWindowViewModel(
            Substitute.For<ISpeciesNameProvider>(),
            gameDataProvider: gameDataProvider,
            encounterChanceProvider: chanceProvider)
        {
            SpeciesInfoDownloadDelay = TimeSpan.Zero
        };
        var progress = new PokedexProgress(1, 1, 3, new HashSet<int> { 2 }, new HashSet<int> { 2 });
        viewModel.ShowProgress(new SaveFileReadResult(SaveFileKind.NintendoDs, progress, GameFamily.Black2White2, SaveGame.White2));
        await viewModel.GameIndexApplied;
        viewModel.SelectedSpecies = viewModel.Species.Single(row => row.SpeciesId == 2);
        return viewModel;
    }
}
