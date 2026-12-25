using System.Globalization;
using FullDex.Application;
using FullDex.Desktop.Resources;
using FullDex.Domain;
using NSubstitute;
using Xunit;

namespace FullDex.Desktop.Tests.Unit;

/// <summary>
/// Verifies the species list and detail presentation state.
/// </summary>
public sealed class SpeciesListViewModelTests
{
    /// <summary>
    /// Verifies that a species that has not been seen keeps its name and sprite hidden.
    /// </summary>
    [Fact]
    public void Not_seen_species_hides_name_and_sprite()
    {
        // Arrange
        var row = new SpeciesStateViewModel(610, "Axew", SpeciesProgressState.NotSeen);

        // Act
        var displayName = row.DisplayName;

        // Assert
        Assert.Equal(UiText.UnknownSpeciesName, displayName);
        Assert.False(row.ShowsIdentity);
        Assert.True(row.IsNotSeen);
        Assert.DoesNotContain("Axew", row.AccessibleName, StringComparison.Ordinal);
    }

    /// <summary>
    /// Verifies that revealing a species that has not been seen shows its name and keeps its state.
    /// </summary>
    [Fact]
    public void Revealed_not_seen_species_shows_name()
    {
        // Arrange
        var row = new SpeciesStateViewModel(610, "Axew", SpeciesProgressState.NotSeen);

        // Act
        row.SetRevealed(true);

        // Assert
        Assert.Equal("Axew", row.DisplayName);
        Assert.True(row.ShowsIdentity);
        Assert.True(row.IsRevealedUnseen);
        Assert.Equal(UiText.NotSeen, row.State);
    }

    /// <summary>
    /// Verifies that unseen species stay hidden until the window option shows them.
    /// </summary>
    [Fact]
    public async Task Unseen_species_are_hidden_by_default()
    {
        // Arrange
        var nameProvider = Substitute.For<ISpeciesNameProvider>();
        nameProvider.GetName(Arg.Any<int>()).Returns(callInfo => $"Species {callInfo.Arg<int>()}");
        var viewModel = new MainWindowViewModel(nameProvider);
        var progress = new PokedexProgress(0, 0, 2, new HashSet<int>(), new HashSet<int>());

        // Act
        viewModel.ShowProgress(new SaveFileReadResult(SaveFileKind.NintendoDs, progress));
        await viewModel.GameIndexApplied;

        // Assert
        Assert.False(viewModel.ShowUnseenSpecies);
        Assert.All(viewModel.Species, row => Assert.False(row.ShowsIdentity));
    }

    /// <summary>
    /// Verifies that unseen species are shown when the saved preferences say so.
    /// </summary>
    [Fact]
    public async Task Saved_preference_shows_unseen_species()
    {
        // Arrange
        var nameProvider = Substitute.For<ISpeciesNameProvider>();
        nameProvider.GetName(Arg.Any<int>()).Returns(callInfo => $"Species {callInfo.Arg<int>()}");
        var preferencesStore = Substitute.For<IUserPreferencesStore>();
        preferencesStore.Load().Returns(new UserPreferences(ShowUnseenSpecies: true));
        var viewModel = new MainWindowViewModel(nameProvider, preferencesStore: preferencesStore);
        var progress = new PokedexProgress(0, 0, 2, new HashSet<int>(), new HashSet<int>());

        // Act
        viewModel.ShowProgress(new SaveFileReadResult(SaveFileKind.NintendoDs, progress));
        await viewModel.GameIndexApplied;

        // Assert
        Assert.True(viewModel.ShowUnseenSpecies);
        Assert.All(viewModel.Species, row => Assert.True(row.ShowsIdentity));
        preferencesStore.DidNotReceive().Save(Arg.Any<UserPreferences>());
    }

    /// <summary>
    /// Verifies that changing the unseen species option saves it for the next launch.
    /// </summary>
    [Fact]
    public void Changing_unseen_option_saves_preference()
    {
        // Arrange
        var nameProvider = Substitute.For<ISpeciesNameProvider>();
        var preferencesStore = Substitute.For<IUserPreferencesStore>();
        preferencesStore.Load().Returns(UserPreferences.Default);
        var viewModel = new MainWindowViewModel(nameProvider, preferencesStore: preferencesStore);

        // Act
        viewModel.ShowUnseenSpecies = true;
        viewModel.ShowUnseenSpecies = true;

        // Assert
        preferencesStore.Received(1).Save(new UserPreferences(ShowUnseenSpecies: true));
    }

    /// <summary>
    /// Verifies that changing the all species data option saves it with the unseen species option.
    /// </summary>
    [Fact]
    public void Changing_all_data_option_saves_preference()
    {
        // Arrange
        var nameProvider = Substitute.For<ISpeciesNameProvider>();
        var preferencesStore = Substitute.For<IUserPreferencesStore>();
        preferencesStore.Load().Returns(new UserPreferences(ShowUnseenSpecies: true));
        var viewModel = new MainWindowViewModel(nameProvider, preferencesStore: preferencesStore);

        // Act
        viewModel.ShowAllSpeciesData = true;

        // Assert
        preferencesStore.Received(1).Save(new UserPreferences(ShowUnseenSpecies: true, ShowAllSpeciesData: true));
    }

    /// <summary>
    /// Verifies that the all species data option is restored from the saved preferences.
    /// </summary>
    [Fact]
    public void Saved_preference_shows_all_species_data()
    {
        // Arrange
        var nameProvider = Substitute.For<ISpeciesNameProvider>();
        var preferencesStore = Substitute.For<IUserPreferencesStore>();
        preferencesStore.Load().Returns(new UserPreferences(ShowUnseenSpecies: false, ShowAllSpeciesData: true));

        // Act
        var viewModel = new MainWindowViewModel(nameProvider, preferencesStore: preferencesStore);

        // Assert
        Assert.True(viewModel.ShowAllSpeciesData);
        Assert.False(viewModel.ShowUnseenSpecies);
    }

    /// <summary>
    /// Verifies that selecting a species shows the Info tab.
    /// </summary>
    [Fact]
    public async Task Selected_species_shows_info_tab()
    {
        // Arrange
        var nameProvider = Substitute.For<ISpeciesNameProvider>();
        var viewModel = new MainWindowViewModel(nameProvider);
        var progress = new PokedexProgress(0, 0, 3, new HashSet<int>(), new HashSet<int>());

        // Act
        viewModel.ShowProgress(new SaveFileReadResult(SaveFileKind.NintendoDs, progress));
        await viewModel.GameIndexApplied;

        // Assert
        Assert.Equal([SpeciesDetailTab.Info], viewModel.DetailTabs.Select(option => option.Tab));
        Assert.Equal(SpeciesDetailTab.Info, viewModel.SelectedDetailTab?.Tab);
        Assert.True(viewModel.IsInfoTabSelected);
    }

    /// <summary>
    /// Verifies that a caught species with base stats for the save's game shows the Stats tab.
    /// </summary>
    [Fact]
    public async Task Caught_species_with_base_stats_shows_stats_tab()
    {
        // Arrange
        var statsProvider = Substitute.For<ISpeciesGameDataProvider>();
        statsProvider.GetLocations(Arg.Any<int>(), Arg.Any<GameFamily>(), Arg.Any<string>()).Returns((IReadOnlyList<SpeciesLocation>?)null);
        statsProvider.GetBaseStats(1, GameFamily.BlackWhite).Returns(new SpeciesBaseStats(45, 49, 49, 65, 65, 45));
        var viewModel = new MainWindowViewModel(Substitute.For<ISpeciesNameProvider>(), gameDataProvider: statsProvider);
        var progress = new PokedexProgress(1, 1, 3, new HashSet<int> { 1 }, new HashSet<int> { 1 });

        // Act
        viewModel.ShowProgress(new SaveFileReadResult(SaveFileKind.NintendoDs, progress, GameFamily.BlackWhite));
        await viewModel.GameIndexApplied;

        // Assert
        Assert.Equal([SpeciesDetailTab.Info, SpeciesDetailTab.Stats], viewModel.DetailTabs.Select(option => option.Tab));
        Assert.Equal("318", viewModel.SelectedSpeciesStats?.TotalText);
        Assert.Equal([45, 49, 49, 65, 65, 45], viewModel.SelectedSpeciesStats?.Stats.Select(row => row.Value));
    }

    /// <summary>
    /// Verifies that a seen species hides its base stats until "Show all species data" is on.
    /// </summary>
    [Fact]
    public async Task Seen_species_shows_stats_tab_only_with_all_species_data()
    {
        // Arrange
        var statsProvider = Substitute.For<ISpeciesGameDataProvider>();
        statsProvider.GetLocations(Arg.Any<int>(), Arg.Any<GameFamily>(), Arg.Any<string>()).Returns((IReadOnlyList<SpeciesLocation>?)null);
        statsProvider.GetBaseStats(1, GameFamily.BlackWhite).Returns(new SpeciesBaseStats(45, 49, 49, 65, 65, 45));
        var viewModel = new MainWindowViewModel(Substitute.For<ISpeciesNameProvider>(), gameDataProvider: statsProvider);
        var progress = new PokedexProgress(1, 0, 3, new HashSet<int> { 1 }, new HashSet<int>());
        viewModel.ShowProgress(new SaveFileReadResult(SaveFileKind.NintendoDs, progress, GameFamily.BlackWhite));
        await viewModel.GameIndexApplied;
        var tabsWithOptionOff = viewModel.DetailTabs.Select(option => option.Tab).ToArray();

        // Act
        viewModel.ShowAllSpeciesData = true;

        // Assert
        Assert.Equal([SpeciesDetailTab.Info], tabsWithOptionOff);
        Assert.Equal([SpeciesDetailTab.Info, SpeciesDetailTab.Stats], viewModel.DetailTabs.Select(option => option.Tab));
        Assert.NotNull(viewModel.SelectedSpeciesStats);
    }

    /// <summary>
    /// Verifies that the Stats tab stays selected for the next species that has stats.
    /// </summary>
    [Fact]
    public async Task Stats_tab_stays_selected_when_species_changes()
    {
        // Arrange
        var statsProvider = Substitute.For<ISpeciesGameDataProvider>();
        statsProvider.GetBaseStats(Arg.Any<int>(), GameFamily.BlackWhite).Returns(new SpeciesBaseStats(1, 1, 1, 1, 1, 1));
        var viewModel = new MainWindowViewModel(Substitute.For<ISpeciesNameProvider>(), gameDataProvider: statsProvider);
        var progress = new PokedexProgress(2, 2, 3, new HashSet<int> { 1, 2 }, new HashSet<int> { 1, 2 });
        viewModel.ShowProgress(new SaveFileReadResult(SaveFileKind.NintendoDs, progress, GameFamily.BlackWhite));
        await viewModel.GameIndexApplied;
        viewModel.SelectedDetailTab = viewModel.DetailTabs.Single(option => option.Tab == SpeciesDetailTab.Stats);

        // Act
        viewModel.SelectedSpecies = viewModel.VisibleSpecies[1];

        // Assert
        Assert.True(viewModel.IsStatsTabSelected);
        Assert.False(viewModel.IsInfoTabSelected);
    }

    /// <summary>
    /// Verifies that a species without stats for the save's game doesn't show the Stats tab.
    /// </summary>
    [Fact]
    public async Task Species_without_base_stats_hides_stats_tab()
    {
        // Arrange
        var statsProvider = Substitute.For<ISpeciesGameDataProvider>();
        statsProvider.GetLocations(Arg.Any<int>(), Arg.Any<GameFamily>(), Arg.Any<string>()).Returns((IReadOnlyList<SpeciesLocation>?)null);
        statsProvider.GetBaseStats(Arg.Any<int>(), Arg.Any<GameFamily>()).Returns((SpeciesBaseStats?)null);
        var viewModel = new MainWindowViewModel(Substitute.For<ISpeciesNameProvider>(), gameDataProvider: statsProvider);
        var progress = new PokedexProgress(1, 1, 3, new HashSet<int> { 1 }, new HashSet<int> { 1 });

        // Act
        viewModel.ShowProgress(new SaveFileReadResult(SaveFileKind.GameBoyAdvance, progress, GameFamily.FireRedLeafGreen));
        await viewModel.GameIndexApplied;

        // Assert
        Assert.Equal([SpeciesDetailTab.Info], viewModel.DetailTabs.Select(option => option.Tab));
        Assert.Null(viewModel.SelectedSpeciesStats);
    }

    /// <summary>
    /// Verifies that the base stat rows are labeled in the order the games list them.
    /// </summary>
    [Fact]
    public void Base_stat_rows_follow_game_order()
    {
        // Arrange
        var stats = new SpeciesBaseStats(1, 2, 3, 4, 5, 6);

        // Act
        var viewModel = SpeciesStatsViewModel.FromBaseStats(stats, CultureInfo.InvariantCulture);

        // Assert
        Assert.Equal(
            [UiText.HitPointsStat, UiText.AttackStat, UiText.DefenseStat, UiText.SpecialAttackStat, UiText.SpecialDefenseStat, UiText.SpeedStat],
            viewModel.Stats.Select(row => row.Label));
        Assert.Equal([1, 2, 3, 4, 5, 6], viewModel.Stats.Select(row => row.Value));
        Assert.Equal("21", viewModel.TotalText);
    }

    /// <summary>
    /// Verifies that a Generation I species shows one Special row instead of Special Attack and Special Defense.
    /// </summary>
    [Fact]
    public void Single_special_stat_shows_one_special_row()
    {
        // Arrange
        var stats = new SpeciesBaseStats(1, 2, 3, 4, 4, 6, HasSingleSpecial: true);

        // Act
        var viewModel = SpeciesStatsViewModel.FromBaseStats(stats, CultureInfo.InvariantCulture);

        // Assert
        Assert.Equal(
            [UiText.HitPointsStat, UiText.AttackStat, UiText.DefenseStat, UiText.SpecialStat, UiText.SpeedStat],
            viewModel.Stats.Select(row => row.Label));
        Assert.Equal([1, 2, 3, 4, 6], viewModel.Stats.Select(row => row.Value));
        Assert.Equal("16", viewModel.TotalText);
    }

    /// <summary>
    /// Verifies that the type effectiveness groups follow the multiplier order and skip regular damage.
    /// </summary>
    [Fact]
    public void Type_effectiveness_groups_attacking_types_by_multiplier()
    {
        // Arrange
        var types = new SpeciesTypes(PokemonType.Grass, PokemonType.Poison);

        // Act
        var viewModel = SpeciesTypeEffectivenessViewModel.FromTypes(types, GameFamily.FireRedLeafGreen);

        // Assert
        Assert.Equal(["×2", "×½", "×¼"], viewModel.Groups.Select(group => group.MultiplierText));
        Assert.Equal(
            [PokemonType.Flying, PokemonType.Fire, PokemonType.Psychic, PokemonType.Ice],
            viewModel.Groups[0].Types.Select(badge => badge.Type));
        Assert.Equal([PokemonType.Grass], viewModel.Groups[2].Types.Select(badge => badge.Type));
        Assert.StartsWith(UiText.QuarterDamage, viewModel.Groups[2].AccessibleName, StringComparison.Ordinal);
    }

    /// <summary>
    /// Verifies that a species with types but no base stats for the save's game still shows the Stats tab.
    /// </summary>
    [Fact]
    public async Task Species_with_types_and_no_base_stats_shows_stats_tab()
    {
        // Arrange
        var gameDataProvider = Substitute.For<ISpeciesGameDataProvider>();
        gameDataProvider.GetBaseStats(Arg.Any<int>(), Arg.Any<GameFamily>()).Returns((SpeciesBaseStats?)null);
        gameDataProvider.GetTypes(386, GameFamily.FireRedLeafGreen).Returns(new SpeciesTypes(PokemonType.Psychic));
        var viewModel = new MainWindowViewModel(Substitute.For<ISpeciesNameProvider>(), gameDataProvider: gameDataProvider);
        var progress = new PokedexProgress(1, 1, 386, new HashSet<int> { 386 }, new HashSet<int> { 386 });

        // Act
        viewModel.ShowProgress(new SaveFileReadResult(SaveFileKind.GameBoyAdvance, progress, GameFamily.FireRedLeafGreen));
        await viewModel.GameIndexApplied;
        viewModel.SelectedSpecies = viewModel.VisibleSpecies.Single(row => row.SpeciesId == 386);

        // Assert
        Assert.Contains(viewModel.DetailTabs, option => option.Tab == SpeciesDetailTab.Stats);
        Assert.Null(viewModel.SelectedSpeciesStats);
        Assert.NotNull(viewModel.SelectedSpeciesTypeEffectiveness);
    }

    /// <summary>
    /// Verifies that a seen species hides its type effectiveness until "Show all species data" is on.
    /// </summary>
    [Fact]
    public async Task Seen_species_hides_type_effectiveness_without_all_species_data()
    {
        // Arrange
        var gameDataProvider = Substitute.For<ISpeciesGameDataProvider>();
        gameDataProvider.GetTypes(1, GameFamily.BlackWhite).Returns(new SpeciesTypes(PokemonType.Grass, PokemonType.Poison));
        var viewModel = new MainWindowViewModel(Substitute.For<ISpeciesNameProvider>(), gameDataProvider: gameDataProvider);
        var progress = new PokedexProgress(1, 0, 3, new HashSet<int> { 1 }, new HashSet<int>());
        viewModel.ShowProgress(new SaveFileReadResult(SaveFileKind.NintendoDs, progress, GameFamily.BlackWhite));
        await viewModel.GameIndexApplied;
        var effectivenessWithOptionOff = viewModel.SelectedSpeciesTypeEffectiveness;

        // Act
        viewModel.ShowAllSpeciesData = true;

        // Assert
        Assert.Null(effectivenessWithOptionOff);
        Assert.NotNull(viewModel.SelectedSpeciesTypeEffectiveness);
    }

    /// <summary>
    /// Verifies that the training rows follow the Info tab order and format the EV yield with stat names.
    /// </summary>
    [Fact]
    public void Training_rows_follow_info_tab_order()
    {
        // Arrange
        var data = new SpeciesTrainingData(45, new EffortValueYield(0, 0, 0, 2, 1, 0), 64, LevelingRate.MediumSlow, 70);

        // Act
        var rows = SpeciesTrainingRows.Create(data, CultureInfo.InvariantCulture);

        // Assert
        Assert.Equal(
            [
                new SpeciesDataRow(UiText.CatchRateLabel, "45"),
                new SpeciesDataRow(UiText.EffortValueYieldLabel, $"2 {UiText.SpecialAttackStat}, 1 {UiText.SpecialDefenseStat}"),
                new SpeciesDataRow(UiText.BaseExperienceLabel, "64"),
                new SpeciesDataRow(UiText.LevelingRateLabel, UiText.Get("LevelingRateMediumSlow")),
                new SpeciesDataRow(UiText.BaseFriendshipLabel, "70")
            ],
            rows);
    }

    /// <summary>
    /// Verifies that a training value the save's games disagree on is left out.
    /// </summary>
    [Fact]
    public void Training_rows_leave_out_unknown_values()
    {
        // Arrange
        var data = new SpeciesTrainingData(3, null, 270, LevelingRate.Slow, 0);

        // Act
        var rows = SpeciesTrainingRows.Create(data, CultureInfo.InvariantCulture);

        // Assert
        Assert.DoesNotContain(rows, row => row.Label == UiText.EffortValueYieldLabel);
        Assert.Equal(4, rows.Count);
    }

    /// <summary>
    /// Verifies that the breeding rows name the egg groups and give the hatch time in steps.
    /// </summary>
    [Fact]
    public void Breeding_rows_name_egg_groups_and_hatch_steps()
    {
        // Arrange
        var data = new SpeciesBreedingData(new SpeciesEggGroups(EggGroup.Monster, EggGroup.Grass), 5140);

        // Act
        var rows = SpeciesBreedingRows.Create(data, CultureInfo.InvariantCulture);

        // Assert
        Assert.Equal(
            [
                new SpeciesDataRow(UiText.EggGroupsLabel, $"{UiText.Get("EggGroupMonster")} / {UiText.Get("EggGroupGrass")}"),
                new SpeciesDataRow(UiText.HatchTimeLabel, string.Format(CultureInfo.InvariantCulture, UiText.HatchStepsFormat, "5,140"))
            ],
            rows);
    }

    /// <summary>
    /// Verifies that a caught species shows its training rows in the Info tab.
    /// </summary>
    [Fact]
    public async Task Caught_species_shows_training_rows()
    {
        // Arrange
        var gameDataProvider = Substitute.For<ISpeciesGameDataProvider>();
        gameDataProvider.GetTrainingData(1, GameFamily.BlackWhite)
            .Returns(new SpeciesTrainingData(45, new EffortValueYield(0, 0, 0, 1, 0, 0), 64, LevelingRate.MediumSlow, 70));
        var viewModel = new MainWindowViewModel(Substitute.For<ISpeciesNameProvider>(), gameDataProvider: gameDataProvider);
        var progress = new PokedexProgress(1, 1, 3, new HashSet<int> { 1 }, new HashSet<int> { 1 });

        // Act
        viewModel.ShowProgress(new SaveFileReadResult(SaveFileKind.NintendoDs, progress, GameFamily.BlackWhite));
        await viewModel.GameIndexApplied;

        // Assert
        Assert.Equal(5, viewModel.InfoTab.DataRows.Count);
        Assert.True(viewModel.InfoTab.HasDataRows);
    }

    /// <summary>
    /// Verifies that the tab shortcut does nothing before a save is loaded.
    /// </summary>
    [Fact]
    public void Tab_shortcut_without_species_selects_nothing()
    {
        // Arrange
        var viewModel = new MainWindowViewModel(Substitute.For<ISpeciesNameProvider>());

        // Act
        var selected = viewModel.SelectAdjacentDetailTab(forward: true);

        // Assert
        Assert.False(selected);
        Assert.Null(viewModel.SelectedDetailTab);
    }

    /// <summary>
    /// Verifies that moving between tabs wraps around at both ends, as Ctrl+Tab and Ctrl+Shift+Tab do.
    /// </summary>
    [Theory]
    [InlineData(nameof(SpeciesDetailTab.Info), true, nameof(SpeciesDetailTab.Stats))]
    [InlineData(nameof(SpeciesDetailTab.Area), true, nameof(SpeciesDetailTab.Info))]
    [InlineData(nameof(SpeciesDetailTab.Info), false, nameof(SpeciesDetailTab.Area))]
    [InlineData(nameof(SpeciesDetailTab.Stats), false, nameof(SpeciesDetailTab.Info))]
    public void Adjacent_tab_wraps_around(string currentTab, bool forward, string expectedTab)
    {
        // Arrange
        var current = Enum.Parse<SpeciesDetailTab>(currentTab);
        var expected = Enum.Parse<SpeciesDetailTab>(expectedTab);
        SpeciesDetailTabOption[] options =
        [
            SpeciesDetailTabOption.For(SpeciesDetailTab.Info),
            SpeciesDetailTabOption.For(SpeciesDetailTab.Stats),
            SpeciesDetailTabOption.For(SpeciesDetailTab.Area)
        ];

        // Act
        var adjacent = SpeciesDetailTabOption.Adjacent(options, SpeciesDetailTabOption.For(current), forward);

        // Assert
        Assert.Equal(expected, adjacent?.Tab);
    }

    /// <summary>
    /// Verifies that a caught species shows its padded number, name, and sprite.
    /// </summary>
    [Fact]
    public void Caught_species_shows_number_name_and_sprite()
    {
        // Arrange
        var row = new SpeciesStateViewModel(7, "Squirtle", SpeciesProgressState.Caught);

        // Act
        var numberText = row.NumberText;

        // Assert
        Assert.Equal("007", numberText);
        Assert.Equal("Squirtle", row.DisplayName);
        Assert.NotNull(row.SpriteUrl);
        Assert.True(row.IsCaught);
        Assert.False(row.IsSeenOnly);
    }

    /// <summary>
    /// Verifies that loading progress selects the first species for the detail panel.
    /// </summary>
    [Fact]
    public async Task Showing_progress_selects_first_species()
    {
        // Arrange
        var nameProvider = Substitute.For<ISpeciesNameProvider>();
        nameProvider.GetName(Arg.Any<int>()).Returns(callInfo => $"Species {callInfo.Arg<int>()}");
        var viewModel = new MainWindowViewModel(nameProvider);
        var progress = new PokedexProgress(0, 0, 3, new HashSet<int>(), new HashSet<int>());

        // Act
        viewModel.ShowProgress(new SaveFileReadResult(SaveFileKind.NintendoDs, progress));
        await viewModel.GameIndexApplied;

        // Assert
        Assert.Equal(3, viewModel.Species.Count);
        Assert.Same(viewModel.Species[0], viewModel.SelectedSpecies);
    }
}
