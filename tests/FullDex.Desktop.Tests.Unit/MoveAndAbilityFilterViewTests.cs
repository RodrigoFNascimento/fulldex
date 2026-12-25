using FullDex.Application;
using FullDex.Desktop.Resources;
using FullDex.Domain;
using NSubstitute;
using Xunit;

namespace FullDex.Desktop.Tests.Unit;

/// <summary>
/// Verifies the move and ability filters above the species list.
/// </summary>
public sealed class MoveAndAbilityFilterViewTests
{
    private const int Pikachu = 25;
    private const int Raichu = 26;
    private const int Voltorb = 100;
    private const int Thunderbolt = 85;
    private const int Explosion = 153;
    private const int Static = 9;
    private const int Soundproof = 43;

    private static readonly SaveIdentity Identity = new(SaveFileKind.NintendoDs, GameFamily.BlackWhite, "RED", 1);

    /// <summary>
    /// Verifies that the filters list the moves and abilities of the species index by name.
    /// </summary>
    [Fact]
    public async Task Filters_appear_once_the_index_is_built()
    {
        // Arrange
        var viewModel = CreateViewModel(showAllSpeciesData: false);

        // Act
        viewModel.ShowProgress(CreateResult(GameFamily.BlackWhite, caught: [Pikachu]));
        await viewModel.GameIndexApplied;

        // Assert
        Assert.Equal([UiText.AllMoves, "Explosion", "Thunderbolt"], viewModel.Filters.MoveFilters.Select(option => option.Label));
        Assert.Equal([UiText.AllAbilities, "Soundproof", "Static"], viewModel.Filters.AbilityFilters.Select(option => option.Label));
    }

    /// <summary>
    /// Verifies that the move filter matches only species whose moves the detail panel shows.
    /// </summary>
    [Fact]
    public async Task Move_filter_does_not_reveal_moves_of_species_not_caught()
    {
        // Arrange
        var viewModel = CreateViewModel(showAllSpeciesData: false);
        viewModel.ShowProgress(CreateResult(GameFamily.BlackWhite, caught: [Pikachu], seen: [Raichu, Voltorb]));
        await viewModel.GameIndexApplied;

        // Act
        viewModel.Filters.SelectedMoveFilter = viewModel.Filters.MoveFilters.Single(option => option.Value == Thunderbolt);

        // Assert
        Assert.Equal([Pikachu], viewModel.VisibleSpecies.Select(row => row.SpeciesId));
    }

    /// <summary>
    /// Verifies that the filters match every named species while "Show all species data" is on, and combine.
    /// </summary>
    [Fact]
    public async Task Move_and_ability_filters_combine_with_all_species_data()
    {
        // Arrange
        var viewModel = CreateViewModel(showAllSpeciesData: true);
        viewModel.ShowProgress(CreateResult(GameFamily.BlackWhite, caught: [Pikachu], seen: [Raichu, Voltorb]));
        await viewModel.GameIndexApplied;
        viewModel.Filters.SelectedMoveFilter = viewModel.Filters.MoveFilters.Single(option => option.Value == Thunderbolt);
        var thunderboltLearners = viewModel.VisibleSpecies.Select(row => row.SpeciesId).ToArray();

        // Act
        viewModel.Filters.SelectedAbilityFilter = viewModel.Filters.AbilityFilters.Single(option => option.Value == Soundproof);

        // Assert
        Assert.Equal([Pikachu, Raichu, Voltorb], thunderboltLearners);
        Assert.Equal([Voltorb], viewModel.VisibleSpecies.Select(row => row.SpeciesId));
    }

    /// <summary>
    /// Verifies that a reload keeps the chosen move and a new save resets it.
    /// </summary>
    [Fact]
    public async Task Reload_keeps_the_move_filter_and_a_new_save_resets_it()
    {
        // Arrange
        var viewModel = CreateViewModel(showAllSpeciesData: true);
        viewModel.ShowProgress(CreateResult(GameFamily.BlackWhite, caught: [Pikachu], seen: [Voltorb]));
        await viewModel.GameIndexApplied;
        viewModel.Filters.SelectedMoveFilter = viewModel.Filters.MoveFilters.Single(option => option.Value == Explosion);

        // Act
        viewModel.ReloadProgress(CreateResult(GameFamily.BlackWhite, caught: [Pikachu, Voltorb]));
        var afterReload = viewModel.Filters.SelectedMoveFilter?.Value;
        viewModel.ShowProgress(CreateResult(GameFamily.BlackWhite, caught: [Pikachu], identity: Identity with { TrainerName = "BLUE" }));
        await viewModel.GameIndexApplied;

        // Assert
        Assert.Equal(Explosion, afterReload);
        Assert.Null(viewModel.Filters.SelectedMoveFilter?.Value);
        Assert.Same(viewModel.Filters.MoveFilters[0], viewModel.Filters.SelectedMoveFilter);
    }

    /// <summary>
    /// Verifies that a game without abilities offers no ability filter.
    /// </summary>
    [Fact]
    public async Task Game_without_abilities_has_no_ability_filter()
    {
        // Arrange
        var viewModel = CreateViewModel(showAllSpeciesData: false);

        // Act
        viewModel.ShowProgress(CreateResult(GameFamily.RedBlue, caught: [Pikachu]));
        await viewModel.GameIndexApplied;

        // Assert
        Assert.True(viewModel.Filters.HasMoveFilter);
        Assert.False(viewModel.Filters.HasAbilityFilter);
    }

    private static ISpeciesGameDataProvider CreateProvider()
    {
        var provider = Substitute.For<ISpeciesGameDataProvider>();
        var thunderbolt = new LearnableMove(Thunderbolt, "Thunderbolt", PokemonType.Electric, Machine: "TM24");
        var explosion = new LearnableMove(Explosion, "Explosion", PokemonType.Normal, Machine: "TM64");
        provider.GetLearnset(Arg.Any<int>(), Arg.Any<GameFamily>(), Arg.Any<string>()).Returns((SpeciesLearnset?)null);
        provider.GetLearnset(Arg.Is<int>(id => id == Pikachu || id == Raichu), Arg.Any<GameFamily>(), Arg.Any<string>())
            .Returns(new SpeciesLearnset([], [thunderbolt], [], []));
        provider.GetLearnset(Voltorb, Arg.Any<GameFamily>(), Arg.Any<string>())
            .Returns(new SpeciesLearnset([], [thunderbolt, explosion], [], []));
        provider.GetAbilities(Arg.Any<int>(), Arg.Any<GameFamily>()).Returns((SpeciesAbilities?)null);
        provider.GetAbilities(Arg.Is<int>(id => id == Pikachu || id == Raichu), GameFamily.BlackWhite)
            .Returns(new SpeciesAbilities([Static], null));
        provider.GetAbilities(Voltorb, GameFamily.BlackWhite).Returns(new SpeciesAbilities([Soundproof, Static], null));
        provider.GetAbilityName(Static, Arg.Any<string>()).Returns("Static");
        provider.GetAbilityName(Soundproof, Arg.Any<string>()).Returns("Soundproof");
        provider.GetLocations(Arg.Any<int>(), Arg.Any<GameFamily>(), Arg.Any<string>(), Arg.Any<SaveGame?>())
            .Returns((IReadOnlyList<SpeciesLocation>?)[]);
        return provider;
    }

    private static MainWindowViewModel CreateViewModel(bool showAllSpeciesData)
    {
        var store = Substitute.For<IUserPreferencesStore>();
        store.Load().Returns(new UserPreferences(ShowUnseenSpecies: false, ShowAllSpeciesData: showAllSpeciesData));
        var names = Substitute.For<ISpeciesNameProvider>();
        names.GetName(Arg.Any<int>()).Returns(callInfo => $"Species {callInfo.Arg<int>()}");
        return new MainWindowViewModel(names, preferencesStore: store, gameDataProvider: CreateProvider());
    }

    private static SaveFileReadResult CreateResult(GameFamily family, int[] caught, int[]? seen = null, SaveIdentity? identity = null)
    {
        var seenSpecies = caught.Concat(seen ?? []).ToHashSet();
        return new(
            family == GameFamily.RedBlue ? SaveFileKind.GameBoy : SaveFileKind.NintendoDs,
            new PokedexProgress(seenSpecies.Count, caught.Length, 151, seenSpecies, caught.ToHashSet()),
            family,
            Identity: (identity ?? Identity) with { Family = family, Kind = family == GameFamily.RedBlue ? SaveFileKind.GameBoy : SaveFileKind.NintendoDs });
    }
}
