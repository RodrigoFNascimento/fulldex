using System.Globalization;
using FullDex.Application;
using FullDex.Desktop;
using FullDex.Desktop.Resources;
using FullDex.Domain;
using NSubstitute;
using Xunit;

namespace FullDex.Architecture.Tests;

/// <summary>
/// Verifies the type, generation, and goal filters and the sort orders above the species list.
/// </summary>
public sealed class PlanningHelpersViewTests
{
    private const int Bulbasaur = 1;
    private const int Ivysaur = 2;
    private const int Charmander = 4;
    private const int Squirtle = 7;
    private const int Abra = 63;
    private const int Kadabra = 64;
    private const int Alakazam = 65;

    private static readonly EvolutionChain AbraFamily = new(
    [
        new EvolutionStage(Abra, 0, []),
        new EvolutionStage(Kadabra, 1, [new EvolutionCondition(EvolutionTrigger.Level, 16)]),
        new EvolutionStage(Alakazam, 2, [new EvolutionCondition(EvolutionTrigger.Trade)])
    ]);

    /// <summary>Verifies that the ready-to-evolve goal lists species whose previous stage is caught, with the method.</summary>
    [Fact]
    public async Task Ready_to_evolve_goal_lists_evolutions_with_their_method()
    {
        // Arrange
        var viewModel = CreateViewModel();
        viewModel.ShowProgress(CreateResult(caught: [Abra, Kadabra], seen: [Abra, Kadabra]));
        await viewModel.GameIndexApplied;
        var goal = viewModel.Goals.Single(option => option.Goal == SpeciesGoal.ReadyToEvolve);
        viewModel.ShowsPlanner = true;

        // Act
        viewModel.SelectedGoal = goal;

        // Assert
        var culture = CultureInfo.CurrentCulture;
        var expected = string.Format(
            culture,
            UiText.ReadyToEvolveNoteFormat,
            string.Format(culture, UiText.ReadyToEvolveFromFormat, "Kadabra"),
            string.Format(culture, UiText.Get("EvolutionTrade"), (object?)null));
        var row = Assert.Single(viewModel.PlannerSpecies);
        Assert.Equal(Alakazam, row.SpeciesId);
        Assert.Equal(expected, row.PlanNote);
        Assert.EndsWith(expected, row.AccessibleName, StringComparison.Ordinal);
        Assert.Equal(string.Format(culture, UiText.GoalReadyToEvolveFormat, 1), goal.Label);
    }

    /// <summary>Verifies that the evolution note disappears when the goal is cleared.</summary>
    [Fact]
    public async Task Clearing_the_goal_hides_the_evolution_note()
    {
        // Arrange
        var viewModel = CreateViewModel();
        viewModel.ShowProgress(CreateResult(caught: [Abra, Kadabra], seen: [Abra, Kadabra]));
        await viewModel.GameIndexApplied;
        viewModel.ShowsPlanner = true;
        viewModel.SelectedGoal = viewModel.Goals.Single(option => option.Goal == SpeciesGoal.ReadyToEvolve);

        // Act
        viewModel.ShowsPokedex = true;

        // Assert
        Assert.Equal(151, viewModel.VisibleSpecies.Count);
        Assert.All(viewModel.Species, row => Assert.False(row.HasPlanNote));
    }

    /// <summary>Verifies that a diploma goal shows its progress and lists the species it still needs.</summary>
    [Fact]
    public async Task Diploma_goal_lists_the_species_still_needed()
    {
        // Arrange
        var viewModel = CreateViewModel();
        var caught = Enumerable.Range(1, 150).Where(speciesId => speciesId != Ivysaur).ToArray();
        viewModel.ShowProgress(CreateResult(caught, caught));
        await viewModel.GameIndexApplied;
        viewModel.ShowsPlanner = true;

        // Act
        var goal = viewModel.Goals.Single(option => option.Goal == SpeciesGoal.Reward);
        viewModel.SelectedGoal = goal;

        // Assert
        Assert.Equal(
            string.Format(CultureInfo.CurrentCulture, UiText.GoalRewardProgressFormat, UiText.RewardDiploma, 149, 150, UiText.RewardCountCaught),
            goal.Label);
        Assert.Equal([Ivysaur], viewModel.PlannerSpecies.Select(row => row.SpeciesId));
    }

    /// <summary>Verifies that the goal stays selected and its progress updates when the save is read again.</summary>
    [Fact]
    public async Task Diploma_goal_updates_when_the_save_is_reloaded()
    {
        // Arrange
        var viewModel = CreateViewModel();
        var caught = Enumerable.Range(1, 150).Where(speciesId => speciesId != Ivysaur).ToArray();
        viewModel.ShowProgress(CreateResult(caught, caught));
        await viewModel.GameIndexApplied;
        viewModel.ShowsPlanner = true;
        viewModel.SelectedGoal = viewModel.Goals.Single(option => option.Goal == SpeciesGoal.Reward);
        var all = Enumerable.Range(1, 150).ToArray();

        // Act
        viewModel.ReloadProgress(CreateResult(all, all));

        // Assert
        Assert.Equal(SpeciesGoal.Reward, viewModel.SelectedGoal?.Goal);
        Assert.Equal(string.Format(CultureInfo.CurrentCulture, UiText.GoalRewardCompleteFormat, UiText.RewardDiploma), viewModel.SelectedGoal?.Label);
        Assert.Empty(viewModel.PlannerSpecies);
    }

    /// <summary>Verifies that the type filter matches only species whose types the detail panel shows.</summary>
    [Fact]
    public async Task Type_filter_does_not_reveal_types_of_species_not_caught()
    {
        // Arrange
        var viewModel = CreateViewModel();
        viewModel.ShowProgress(CreateResult(caught: [Charmander], seen: [Charmander, Squirtle]));
        await viewModel.GameIndexApplied;
        var water = viewModel.TypeFilters.Single(option => option.Value == PokemonType.Water);

        // Act
        viewModel.SelectedTypeFilter = water;
        var hidden = viewModel.VisibleSpecies.Select(row => row.SpeciesId).ToArray();
        viewModel.ShowAllSpeciesData = true;
        var shown = viewModel.VisibleSpecies.Select(row => row.SpeciesId).ToArray();

        // Assert
        Assert.Empty(hidden);
        Assert.Equal([Squirtle], shown);
        Assert.DoesNotContain(viewModel.TypeFilters, option => option.Value == PokemonType.Fairy);
    }

    /// <summary>Verifies that sorting by type groups species by primary type and puts unknown types last.</summary>
    [Fact]
    public async Task Sorting_by_type_groups_species_by_primary_type()
    {
        // Arrange
        var viewModel = CreateViewModel();
        viewModel.ShowProgress(CreateResult(caught: [Bulbasaur, Charmander, Squirtle], seen: [Bulbasaur, Charmander, Squirtle]));
        await viewModel.GameIndexApplied;

        // Act
        viewModel.SelectedSortOrder = viewModel.SortOrders.Single(option => option.Value == SpeciesSortOrder.Type);

        // Assert
        Assert.Equal([Charmander, Squirtle, Bulbasaur, Ivysaur], viewModel.VisibleSpecies.Take(4).Select(row => row.SpeciesId));
    }

    /// <summary>Verifies that the generation filter lists the species a generation introduced.</summary>
    [Fact]
    public async Task Generation_filter_lists_one_generation()
    {
        // Arrange
        var viewModel = CreateViewModel();
        viewModel.ShowProgress(CreateResult(caught: [], seen: [], total: 251));
        await viewModel.GameIndexApplied;

        // Act
        viewModel.SelectedGenerationFilter = viewModel.GenerationFilters.Single(option => option.Value == 2);

        // Assert
        Assert.Equal(3, viewModel.GenerationFilters.Count);
        Assert.True(viewModel.HasGenerationFilter);
        Assert.Equal(Enumerable.Range(152, 100), viewModel.VisibleSpecies.Select(row => row.SpeciesId));
    }

    /// <summary>Verifies that a save of one generation has no generation filter.</summary>
    [Fact]
    public async Task Single_generation_save_has_no_generation_filter()
    {
        // Arrange
        var viewModel = CreateViewModel();

        // Act
        viewModel.ShowProgress(CreateResult(caught: [], seen: []));
        await viewModel.GameIndexApplied;

        // Assert
        Assert.False(viewModel.HasGenerationFilter);
        Assert.DoesNotContain(viewModel.SortOrders, option => option.Value == SpeciesSortOrder.Generation);
    }

    /// <summary>Verifies that every branch of a family is ready when the shared previous stage is caught.</summary>
    [Fact]
    public void Every_branch_of_a_caught_stage_is_ready()
    {
        // Arrange
        var chain = new EvolutionChain(
        [
            new EvolutionStage(133, 0, []),
            new EvolutionStage(134, 1, [new EvolutionCondition(EvolutionTrigger.UseItem, ItemName: "Water Stone")]),
            new EvolutionStage(135, 1, [new EvolutionCondition(EvolutionTrigger.UseItem, ItemName: "Thunder Stone")]),
            new EvolutionStage(136, 1, [new EvolutionCondition(EvolutionTrigger.UseItem, ItemName: "Fire Stone")])
        ]);
        var states = new Dictionary<int, SpeciesProgressState>
        {
            [133] = SpeciesProgressState.Caught,
            [134] = SpeciesProgressState.Seen,
            [135] = SpeciesProgressState.NotSeen,
            [136] = SpeciesProgressState.Caught
        };

        // Act
        var ready = ReadyEvolutions.Find(states.Keys, speciesId => states[speciesId], _ => chain);

        // Assert
        Assert.Equal([134, 135], ready.Keys.Order());
        Assert.All(ready.Values, evolution => Assert.Equal(133, evolution.FromSpeciesId));
    }

    /// <summary>Verifies that only candidates that read as supported saves are listed, newest first.</summary>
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
            locator,
            (path, _) => Task.FromResult(!path.Contains("Other", StringComparison.Ordinal)),
            TestContext.Current.CancellationToken);

        // Assert
        Assert.True(foundSaves.HasSaves);
        Assert.Equal(["RetroArch", "Citra"], foundSaves.Saves.Select(save => save.Emulator));
        Assert.Equal(
            string.Format(CultureInfo.CurrentCulture, UiText.FoundSaveFormat, "Pokemon Emerald.srm", "RetroArch"),
            foundSaves.Saves[0].Label);
    }

    private static MainWindowViewModel CreateViewModel()
    {
        var names = Substitute.For<ISpeciesNameProvider>();
        names.GetName(Arg.Any<int>()).Returns(callInfo => callInfo.Arg<int>() switch
        {
            Abra => "Abra",
            Kadabra => "Kadabra",
            Alakazam => "Alakazam",
            var speciesId => $"Species {speciesId}"
        });
        var gameDataProvider = Substitute.For<ISpeciesGameDataProvider>();
        gameDataProvider
            .GetEvolutionChain(Arg.Is<int>(speciesId => speciesId >= Abra && speciesId <= Alakazam), GameFamily.FireRedLeafGreen, Arg.Any<string>(), Arg.Any<SaveGame?>())
            .Returns(AbraFamily);
        gameDataProvider.GetTypes(Bulbasaur, GameFamily.FireRedLeafGreen).Returns(new SpeciesTypes(PokemonType.Grass, PokemonType.Poison));
        gameDataProvider.GetTypes(Charmander, GameFamily.FireRedLeafGreen).Returns(new SpeciesTypes(PokemonType.Fire));
        gameDataProvider.GetTypes(Squirtle, GameFamily.FireRedLeafGreen).Returns(new SpeciesTypes(PokemonType.Water));
        return new MainWindowViewModel(names, gameDataProvider: gameDataProvider);
    }

    private static SaveFileReadResult CreateResult(int[] caught, int[] seen, int total = 151) => new(
        SaveFileKind.GameBoyAdvance,
        new PokedexProgress(seen.Length, caught.Length, total, seen.ToHashSet(), caught.ToHashSet()),
        GameFamily.FireRedLeafGreen);
}
