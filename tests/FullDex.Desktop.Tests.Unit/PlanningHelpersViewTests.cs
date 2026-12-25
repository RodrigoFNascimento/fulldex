using System.Globalization;
using FullDex.Application;
using FullDex.Desktop.Resources;
using FullDex.Domain;
using NSubstitute;
using Xunit;

namespace FullDex.Desktop.Tests.Unit;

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
    private const int Pikachu = 25;
    private const int Raichu = 26;
    private const int Magnemite = 81;
    private const int Ditto = 132;
    private const int Pichu = 172;
    private const int ThunderStone = 96;

    private static readonly EvolutionChain AbraFamily = new(
    [
        new EvolutionStage(Abra, 0, []),
        new EvolutionStage(Kadabra, 1, [new EvolutionCondition(EvolutionTrigger.Level, 16)]),
        new EvolutionStage(Alakazam, 2, [new EvolutionCondition(EvolutionTrigger.Trade)])
    ]);

    private static readonly EvolutionChain PikachuFamily = new(
    [
        new EvolutionStage(Pichu, 0, []),
        new EvolutionStage(Pikachu, 1, [new EvolutionCondition(EvolutionTrigger.Friendship)]),
        new EvolutionStage(Raichu, 2, [new EvolutionCondition(EvolutionTrigger.UseItem, ItemName: "Thunder Stone", ItemId: ThunderStone)])
    ]);

    /// <summary>
    /// Verifies that the ready-to-evolve goal lists species whose previous stage is owned, with the method.
    /// </summary>
    [Fact]
    public async Task Ready_to_evolve_goal_lists_evolutions_with_their_method()
    {
        // Arrange
        var viewModel = CreateViewModel();
        viewModel.ShowProgress(CreateResult(caught: [Abra, Kadabra], seen: [Abra, Kadabra]));
        await viewModel.GameIndexApplied;
        var goal = viewModel.Planner.Goals.Single(option => option.Goal == SpeciesGoal.ReadyToEvolve);
        viewModel.ShowsPlanner = true;

        // Act
        viewModel.Planner.SelectedGoal = goal;

        // Assert
        var culture = CultureInfo.CurrentCulture;
        var expected = string.Format(
            culture,
            UiText.ReadyToEvolveNoteFormat,
            string.Format(culture, UiText.ReadyToEvolveFromFormat, "Kadabra"),
            string.Format(culture, UiText.Get("EvolutionTrade"), (object?)null));
        var row = Assert.Single(viewModel.Planner.Species);
        Assert.Equal(Alakazam, row.SpeciesId);
        Assert.Equal(expected, row.PlanNote);
        Assert.EndsWith(expected, row.AccessibleName, StringComparison.Ordinal);
        Assert.Equal(string.Format(culture, UiText.GoalReadyToEvolveFormat, 1), goal.Label);
    }

    /// <summary>
    /// Verifies that an item evolution says whether the player has the item, in the bag or held by an owned Pokémon, and
    /// stays listed without it.
    /// </summary>
    [Theory]
    [InlineData(false, false, false)]
    [InlineData(true, false, true)]
    [InlineData(false, true, true)]
    public async Task Ready_to_evolve_goal_says_whether_the_player_has_the_item(bool inBag, bool held, bool hasItem)
    {
        // Arrange
        var viewModel = CreateViewModel();
        var result = CreateResult(caught: [Pichu, Pikachu], seen: [Pichu, Pikachu], total: 386, owned: [Pikachu]);
        var progress = result.Progress with
        {
            Items = inBag ? new Dictionary<int, int> { [ThunderStone] = 1 } : new Dictionary<int, int>(),
            StoredPokemon =
            [
                new StoredPokemon(Pikachu, 0, StoragePlace.Party),
                new StoredPokemon(Abra, 0, StoragePlace.Box, HeldItemId: held ? ThunderStone : 0)
            ]
        };
        viewModel.ShowProgress(result with { Progress = progress });
        await viewModel.GameIndexApplied;
        viewModel.ShowsPlanner = true;

        // Act
        viewModel.Planner.SelectedGoal = viewModel.Planner.Goals.Single(option => option.Goal == SpeciesGoal.ReadyToEvolve);

        // Assert
        var culture = CultureInfo.CurrentCulture;
        var method = string.Format(culture, UiText.Get("EvolutionUseItem"), "Thunder Stone");
        var expected = string.Format(
            culture,
            UiText.ReadyToEvolveNoteFormat,
            string.Format(culture, UiText.ReadyToEvolveFromFormat, "Species 25"),
            string.Format(culture, hasItem ? UiText.ReadyToEvolveHasItemFormat : UiText.ReadyToEvolveNeedsItemFormat, method));
        var row = Assert.Single(viewModel.Planner.Species, row => row.SpeciesId == Raichu);
        Assert.Equal(expected, row.PlanNote);
    }

    /// <summary>
    /// Verifies that a caught previous stage the save no longer holds doesn't make an evolution ready.
    /// </summary>
    [Fact]
    public async Task Ready_to_evolve_goal_needs_an_owned_previous_stage()
    {
        // Arrange
        var viewModel = CreateViewModel();
        viewModel.ShowsPlanner = true;

        // Act
        viewModel.ShowProgress(CreateResult(caught: [Abra, Kadabra], seen: [Abra, Kadabra], owned: [Abra]));
        await viewModel.GameIndexApplied;
        viewModel.Planner.SelectedGoal = viewModel.Planner.Goals.Single(option => option.Goal == SpeciesGoal.ReadyToEvolve);

        // Assert
        Assert.Empty(viewModel.Planner.Species);
        Assert.Equal("0", viewModel.Planner.SelectedGoal?.Count);
    }

    /// <summary>
    /// Verifies that the ready-to-breed goal lists the first stage an owned Pokémon can hatch.
    /// </summary>
    [Fact]
    public async Task Ready_to_breed_goal_lists_the_species_an_owned_pokemon_can_hatch()
    {
        // Arrange
        var viewModel = CreateViewModel();
        viewModel.ShowProgress(CreateResult(caught: [Raichu], seen: [Raichu], total: 386, owned: [Raichu]));
        await viewModel.GameIndexApplied;
        viewModel.ShowsPlanner = true;

        // Act
        viewModel.Planner.SelectedGoal = viewModel.Planner.Goals.Single(option => option.Goal == SpeciesGoal.ReadyToBreed);

        // Assert
        var row = Assert.Single(viewModel.Planner.Species);
        Assert.Equal(Pichu, row.SpeciesId);
        Assert.Equal(string.Format(CultureInfo.CurrentCulture, UiText.ReadyToBreedFormat, "Raichu", "Ditto"), row.PlanNote);
        Assert.Equal(string.Format(CultureInfo.CurrentCulture, UiText.GoalReadyToBreedFormat, 1), viewModel.Planner.SelectedGoal?.Label);
    }

    /// <summary>
    /// Verifies that Red, Blue, and Yellow saves, which have no breeding, have no ready-to-breed goal.
    /// </summary>
    [Fact]
    public async Task Generation_one_save_has_no_ready_to_breed_goal()
    {
        // Arrange
        var viewModel = CreateViewModel();

        // Act
        viewModel.ShowProgress(CreateResult(caught: [Abra], seen: [Abra]) with { Kind = SaveFileKind.GameBoy, Family = GameFamily.RedBlue });
        await viewModel.GameIndexApplied;

        // Assert
        Assert.Contains(viewModel.Planner.Goals, option => option.Goal == SpeciesGoal.ReadyToEvolve);
        Assert.DoesNotContain(viewModel.Planner.Goals, option => option.Goal == SpeciesGoal.ReadyToBreed);
    }

    /// <summary>
    /// Verifies that a genderless parent of another stage needs a Ditto, and the note says whether the player owns one.
    /// </summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Genderless_later_stage_needs_a_ditto(bool ownsDitto)
    {
        // Arrange
        const int magneton = 82;
        var chain = new EvolutionChain([new EvolutionStage(Magnemite, 0, []), new EvolutionStage(magneton, 1, [])]);
        var owned = ownsDitto ? new HashSet<int> { magneton, Ditto } : [magneton];

        // Act
        var ready = ReadyBreedings.Find(
            [Magnemite, magneton, Ditto],
            speciesId => owned.Contains(speciesId) ? SpeciesProgressState.Caught : SpeciesProgressState.NotSeen,
            owned,
            speciesId => speciesId == Ditto ? null : chain,
            _ => new BreedingParent(NeedsDitto: true));

        // Assert
        var breeding = Assert.Single(ready);
        Assert.Equal(Magnemite, breeding.Key);
        Assert.Equal(new ReadyBreeding(magneton, ownsDitto ? BreedingPartner.Ditto : BreedingPartner.MissingDitto), breeding.Value);
    }

    /// <summary>
    /// Verifies that a parent in the Undiscovered egg group can't breed.
    /// </summary>
    [Fact]
    public void Undiscovered_parent_cannot_breed()
    {
        // Arrange
        var undiscovered = new SpeciesEggGroups(EggGroup.Undiscovered);

        // Act
        var parent = BreedingParent.Create(undiscovered, GenderRatio.FromGameValue(254));

        // Assert
        Assert.Null(parent);
    }

    /// <summary>
    /// Verifies that a parent that needs no Ditto is preferred over an earlier one that does.
    /// </summary>
    [Fact]
    public void Parent_that_needs_no_ditto_is_preferred()
    {
        // Arrange
        var chain = PikachuFamily;
        var owned = new HashSet<int> { Pikachu, Raichu };

        // Act
        var ready = ReadyBreedings.Find(
            [Pichu, Pikachu, Raichu],
            speciesId => owned.Contains(speciesId) ? SpeciesProgressState.Caught : SpeciesProgressState.NotSeen,
            owned,
            _ => chain,
            speciesId => new BreedingParent(NeedsDitto: speciesId == Pikachu));

        // Assert
        Assert.Equal(new ReadyBreeding(Raichu, BreedingPartner.Any), ready[Pichu]);
    }

    /// <summary>
    /// Verifies that the evolution note disappears when the goal is cleared.
    /// </summary>
    [Fact]
    public async Task Clearing_the_goal_hides_the_evolution_note()
    {
        // Arrange
        var viewModel = CreateViewModel();
        viewModel.ShowProgress(CreateResult(caught: [Abra, Kadabra], seen: [Abra, Kadabra]));
        await viewModel.GameIndexApplied;
        viewModel.ShowsPlanner = true;
        viewModel.Planner.SelectedGoal = viewModel.Planner.Goals.Single(option => option.Goal == SpeciesGoal.ReadyToEvolve);

        // Act
        viewModel.ShowsPokedex = true;

        // Assert
        Assert.Equal(151, viewModel.VisibleSpecies.Count);
        Assert.All(viewModel.Species, row => Assert.False(row.HasPlanNote));
    }

    /// <summary>
    /// Verifies that a diploma goal shows its progress and lists the species it still needs.
    /// </summary>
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
        var goal = viewModel.Planner.Goals.Single(option => option.Goal == SpeciesGoal.Reward);
        viewModel.Planner.SelectedGoal = goal;

        // Assert
        Assert.Equal(
            string.Format(CultureInfo.CurrentCulture, UiText.GoalRewardProgressFormat, UiText.RewardDiploma, 149, 150, UiText.RewardCountCaught),
            goal.Label);
        Assert.Equal([Ivysaur], viewModel.Planner.Species.Select(row => row.SpeciesId));
    }

    /// <summary>
    /// Verifies that the goal stays selected and its progress updates when the save is read again.
    /// </summary>
    [Fact]
    public async Task Diploma_goal_updates_when_the_save_is_reloaded()
    {
        // Arrange
        var viewModel = CreateViewModel();
        var caught = Enumerable.Range(1, 150).Where(speciesId => speciesId != Ivysaur).ToArray();
        viewModel.ShowProgress(CreateResult(caught, caught));
        await viewModel.GameIndexApplied;
        viewModel.ShowsPlanner = true;
        viewModel.Planner.SelectedGoal = viewModel.Planner.Goals.Single(option => option.Goal == SpeciesGoal.Reward);
        var all = Enumerable.Range(1, 150).ToArray();

        // Act
        viewModel.ReloadProgress(CreateResult(all, all));

        // Assert
        Assert.Equal(SpeciesGoal.Reward, viewModel.Planner.SelectedGoal?.Goal);
        Assert.Equal(string.Format(CultureInfo.CurrentCulture, UiText.GoalRewardCompleteFormat, UiText.RewardDiploma), viewModel.Planner.SelectedGoal?.Label);
        Assert.Empty(viewModel.Planner.Species);
    }

    /// <summary>
    /// Verifies that the type filter matches only species whose types the detail panel shows.
    /// </summary>
    [Fact]
    public async Task Type_filter_does_not_reveal_types_of_species_not_caught()
    {
        // Arrange
        var viewModel = CreateViewModel();
        viewModel.ShowProgress(CreateResult(caught: [Charmander], seen: [Charmander, Squirtle]));
        await viewModel.GameIndexApplied;
        var water = viewModel.Filters.TypeFilters.Single(option => option.Value == PokemonType.Water);

        // Act
        viewModel.Filters.SelectedTypeFilter = water;
        var hidden = viewModel.VisibleSpecies.Select(row => row.SpeciesId).ToArray();
        viewModel.ShowAllSpeciesData = true;
        var shown = viewModel.VisibleSpecies.Select(row => row.SpeciesId).ToArray();

        // Assert
        Assert.Empty(hidden);
        Assert.Equal([Squirtle], shown);
        Assert.DoesNotContain(viewModel.Filters.TypeFilters, option => option.Value == PokemonType.Fairy);
    }

    /// <summary>
    /// Verifies that sorting by type groups species by primary type and puts unknown types last.
    /// </summary>
    [Fact]
    public async Task Sorting_by_type_groups_species_by_primary_type()
    {
        // Arrange
        var viewModel = CreateViewModel();
        viewModel.ShowProgress(CreateResult(caught: [Bulbasaur, Charmander, Squirtle], seen: [Bulbasaur, Charmander, Squirtle]));
        await viewModel.GameIndexApplied;

        // Act
        viewModel.Filters.SelectedSortOrder = viewModel.Filters.SortOrders.Single(option => option.Value == SpeciesSortOrder.Type);

        // Assert
        Assert.Equal([Charmander, Squirtle, Bulbasaur, Ivysaur], viewModel.VisibleSpecies.Take(4).Select(row => row.SpeciesId));
    }

    /// <summary>
    /// Verifies that the generation filter lists the species a generation introduced.
    /// </summary>
    [Fact]
    public async Task Generation_filter_lists_one_generation()
    {
        // Arrange
        var viewModel = CreateViewModel();
        viewModel.ShowProgress(CreateResult(caught: [], seen: [], total: 251));
        await viewModel.GameIndexApplied;

        // Act
        viewModel.Filters.SelectedGenerationFilter = viewModel.Filters.GenerationFilters.Single(option => option.Value == 2);

        // Assert
        Assert.Equal(3, viewModel.Filters.GenerationFilters.Count);
        Assert.True(viewModel.Filters.HasGenerationFilter);
        Assert.Equal(Enumerable.Range(152, 100), viewModel.VisibleSpecies.Select(row => row.SpeciesId));
    }

    /// <summary>
    /// Verifies that a save of one generation has no generation filter.
    /// </summary>
    [Fact]
    public async Task Single_generation_save_has_no_generation_filter()
    {
        // Arrange
        var viewModel = CreateViewModel();

        // Act
        viewModel.ShowProgress(CreateResult(caught: [], seen: []));
        await viewModel.GameIndexApplied;

        // Assert
        Assert.False(viewModel.Filters.HasGenerationFilter);
        Assert.DoesNotContain(viewModel.Filters.SortOrders, option => option.Value == SpeciesSortOrder.Generation);
    }

    /// <summary>
    /// Verifies that every branch of a family is ready when the shared previous stage is owned.
    /// </summary>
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
        var owned = states.Where(state => state.Value == SpeciesProgressState.Caught).Select(state => state.Key).ToHashSet();

        // Act
        var ready = ReadyEvolutions.Find(states.Keys, speciesId => states[speciesId], owned, _ => chain);

        // Assert
        Assert.Equal([134, 135], ready.Keys.Order());
        Assert.All(ready.Values, evolution => Assert.Equal(133, evolution.FromSpeciesId));
    }

    private static MainWindowViewModel CreateViewModel()
    {
        var names = Substitute.For<ISpeciesNameProvider>();
        names.GetName(Arg.Any<int>()).Returns(callInfo => callInfo.Arg<int>() switch
        {
            Abra => "Abra",
            Kadabra => "Kadabra",
            Alakazam => "Alakazam",
            Raichu => "Raichu",
            Ditto => "Ditto",
            var speciesId => $"Species {speciesId}"
        });
        var gameDataProvider = Substitute.For<ISpeciesGameDataProvider>();
        gameDataProvider
            .GetEvolutionChain(Arg.Is<int>(speciesId => speciesId >= Abra && speciesId <= Alakazam), GameFamily.FireRedLeafGreen, Arg.Any<string>(), Arg.Any<SaveGame?>())
            .Returns(AbraFamily);
        gameDataProvider
            .GetEvolutionChain(Arg.Is<int>(speciesId => speciesId == Pichu || speciesId == Pikachu || speciesId == Raichu), GameFamily.FireRedLeafGreen, Arg.Any<string>(), Arg.Any<SaveGame?>())
            .Returns(PikachuFamily);
        gameDataProvider.GetBreedingData(Raichu, GameFamily.FireRedLeafGreen).Returns(new SpeciesBreedingData(new SpeciesEggGroups(EggGroup.Field, EggGroup.Fairy), 2560));
        gameDataProvider.GetGenderRatio(Raichu, GameFamily.FireRedLeafGreen).Returns(GenderRatio.FromGameValue(127));
        gameDataProvider.GetTypes(Bulbasaur, GameFamily.FireRedLeafGreen).Returns(new SpeciesTypes(PokemonType.Grass, PokemonType.Poison));
        gameDataProvider.GetTypes(Charmander, GameFamily.FireRedLeafGreen).Returns(new SpeciesTypes(PokemonType.Fire));
        gameDataProvider.GetTypes(Squirtle, GameFamily.FireRedLeafGreen).Returns(new SpeciesTypes(PokemonType.Water));
        return new MainWindowViewModel(names, gameDataProvider: gameDataProvider);
    }

    private static SaveFileReadResult CreateResult(int[] caught, int[] seen, int total = 151, int[]? owned = null) => new(
        SaveFileKind.GameBoyAdvance,
        new PokedexProgress(seen.Length, caught.Length, total, seen.ToHashSet(), caught.ToHashSet())
        {
            StoredPokemon = [.. (owned ?? caught).Select((speciesId, slot) => new StoredPokemon(speciesId, 0, StoragePlace.Box, Slot: slot))]
        },
        GameFamily.FireRedLeafGreen);
}
