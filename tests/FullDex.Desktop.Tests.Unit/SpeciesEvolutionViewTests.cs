using System.Globalization;
using FullDex.Application;
using FullDex.Desktop.Resources;
using FullDex.Domain;
using NSubstitute;
using Xunit;

namespace FullDex.Desktop.Tests.Unit;

/// <summary>
/// Verifies the evolution family shown in the Evolution tab of the selected species.
/// </summary>
public sealed class SpeciesEvolutionViewTests
{
    private static readonly EvolutionChain BulbasaurFamily = new(
    [
        new EvolutionStage(1, 0, []),
        new EvolutionStage(2, 1, [new EvolutionCondition(EvolutionTrigger.Level, 16)]),
        new EvolutionStage(3, 2, [new EvolutionCondition(EvolutionTrigger.Level, 32)])
    ]);

    /// <summary>
    /// Verifies that a caught species shows the Evolution tab with its family, highlighting the selected stage.
    /// </summary>
    [Fact]
    public async Task Caught_species_shows_evolution_tab()
    {
        // Arrange
        var viewModel = CreateViewModel();

        // Act
        viewModel.ShowProgress(CreateResult(caught: [2], seen: [1, 2]));
        await viewModel.GameIndexApplied;
        viewModel.SelectedSpecies = viewModel.Species.Single(row => row.SpeciesId == 2);

        // Assert
        Assert.Contains(viewModel.DetailTabs, option => option.Tab == SpeciesDetailTab.Evolution);
        var stages = viewModel.SelectedSpeciesEvolution!.Stages;
        Assert.Equal([1, 2, 3], stages.Select(stage => stage.SpeciesId));
        Assert.Equal([false, true, false], stages.Select(stage => stage.IsSelected));
        Assert.Equal([true, false, true], stages.Select(stage => stage.CanSelect));
        Assert.Equal(string.Format(CultureInfo.CurrentCulture, UiText.Get("EvolutionLevel"), 16), stages[1].Condition);
    }

    /// <summary>
    /// Verifies that each stage shows the seen or caught marker of its species, and announces it.
    /// </summary>
    [Fact]
    public async Task Stages_show_their_progress_state()
    {
        // Arrange
        var viewModel = CreateViewModel();

        // Act
        viewModel.ShowProgress(CreateResult(caught: [2], seen: [1, 2]));
        await viewModel.GameIndexApplied;
        viewModel.SelectedSpecies = viewModel.Species.Single(row => row.SpeciesId == 2);

        // Assert
        var stages = viewModel.SelectedSpeciesEvolution!.Stages;
        Assert.Equal(
            [SpeciesProgressState.Seen, SpeciesProgressState.Caught, SpeciesProgressState.NotSeen],
            stages.Select(stage => stage.ProgressState));
        Assert.Equal([false, true, false], stages.Select(stage => stage.IsCaught));
        Assert.Equal([true, false, false], stages.Select(stage => stage.IsSeenOnly));
        Assert.Equal([false, false, true], stages.Select(stage => stage.IsNotSeen));
        Assert.Equal(
            string.Format(CultureInfo.CurrentCulture, UiText.EvolutionStageAccessibleNameFormat, "Bulbasaur", UiText.Seen),
            stages[0].AccessibleName);
        Assert.StartsWith(
            string.Format(CultureInfo.CurrentCulture, UiText.EvolutionStageAccessibleNameFormat, "Ivysaur", UiText.Caught),
            stages[1].AccessibleName,
            StringComparison.Ordinal);
    }

    /// <summary>
    /// Verifies that a stage the save hasn't seen keeps its name hidden.
    /// </summary>
    [Fact]
    public async Task Unseen_stage_keeps_its_name_hidden()
    {
        // Arrange
        var viewModel = CreateViewModel();

        // Act
        viewModel.ShowProgress(CreateResult(caught: [1], seen: [1]));
        await viewModel.GameIndexApplied;
        viewModel.SelectedSpecies = viewModel.Species.Single(row => row.SpeciesId == 1);

        // Assert
        Assert.Equal(["Bulbasaur", UiText.UnknownSpeciesName, UiText.UnknownSpeciesName], viewModel.SelectedSpeciesEvolution!.Stages.Select(stage => stage.Name));
    }

    /// <summary>
    /// Verifies that selecting a stage hidden by the search clears the search and selects the species.
    /// </summary>
    [Fact]
    public async Task Selecting_hidden_stage_clears_search()
    {
        // Arrange
        var viewModel = CreateViewModel();
        viewModel.ShowProgress(CreateResult(caught: [1, 2, 3], seen: [1, 2, 3]));
        await viewModel.GameIndexApplied;
        viewModel.Filters.SearchText = "Ivysaur";
        viewModel.SelectedSpecies = viewModel.VisibleSpecies.Single();

        // Act
        var selected = viewModel.SelectEvolutionStage(3);

        // Assert
        Assert.True(selected);
        Assert.Empty(viewModel.Filters.SearchText);
        Assert.Equal(3, viewModel.SelectedSpecies?.SpeciesId);
        Assert.True(viewModel.SelectedSpeciesEvolution!.Stages[2].IsSelected);
    }

    /// <summary>
    /// Verifies that the status line says that opening a species cleared the search and filters, and that undoing it
    /// restores them and the species selected before.
    /// </summary>
    [Fact]
    public async Task Cleared_search_and_filters_can_be_restored()
    {
        // Arrange
        var viewModel = CreateViewModel();
        viewModel.ShowProgress(CreateResult(caught: [1, 2], seen: [1, 2, 3]));
        await viewModel.GameIndexApplied;
        var caught = viewModel.Filters.StateFilters.Single(option => option.Filter == SpeciesStateFilter.Caught);
        viewModel.Filters.SearchText = "saur";
        viewModel.Filters.SelectedStateFilter = caught;
        viewModel.SelectedSpecies = viewModel.VisibleSpecies.Single(row => row.SpeciesId == 2);
        viewModel.SelectEvolutionStage(3);
        var cleared = (viewModel.StatusMessage, viewModel.CanUndo, viewModel.Filters.SearchText, viewModel.SelectedSpecies?.SpeciesId);

        // Act
        viewModel.RestoreFilters();

        // Assert
        Assert.Equal((UiText.ClearedFilters, true, string.Empty, 3), cleared);
        Assert.Equal("saur", viewModel.Filters.SearchText);
        Assert.Same(caught, viewModel.Filters.SelectedStateFilter);
        Assert.Equal(2, viewModel.SelectedSpecies?.SpeciesId);
        Assert.Equal(UiText.RestoredFilters, viewModel.StatusMessage);
        Assert.False(viewModel.CanUndo);
    }

    /// <summary>
    /// Verifies that a new search ends the offer to restore the cleared one, which would replace it.
    /// </summary>
    [Fact]
    public async Task New_search_ends_the_offer_to_restore_filters()
    {
        // Arrange
        var viewModel = CreateViewModel();
        viewModel.ShowProgress(CreateResult(caught: [1, 2, 3], seen: [1, 2, 3]));
        await viewModel.GameIndexApplied;
        viewModel.Filters.SearchText = "Ivysaur";
        viewModel.SelectEvolutionStage(3);

        // Act
        viewModel.Filters.SearchText = "Venu";

        // Assert
        Assert.False(viewModel.CanUndo);
    }

    /// <summary>
    /// Verifies that clearing the search a second time reports the message again, so that screen readers announce it again.
    /// </summary>
    [Fact]
    public async Task Clearing_the_search_twice_reports_the_message_twice()
    {
        // Arrange
        var viewModel = CreateViewModel();
        viewModel.ShowProgress(CreateResult(caught: [1, 2, 3], seen: [1, 2, 3]));
        await viewModel.GameIndexApplied;
        var messages = new List<string>();
        viewModel.PropertyChanged += (_, args) =>
        {
            if (args.PropertyName == nameof(MainWindowViewModel.StatusMessage))
            {
                messages.Add(viewModel.StatusMessage);
            }
        };

        // Act
        viewModel.Filters.SearchText = "Ivysaur";
        viewModel.SelectEvolutionStage(3);
        viewModel.Filters.SearchText = "Ivysaur";
        viewModel.SelectEvolutionStage(3);

        // Assert
        Assert.Equal([UiText.ClearedFilters, UiText.ClearedFilters], messages);
    }

    /// <summary>
    /// Verifies that opening a species the search already lists keeps the search, and offers no undo.
    /// </summary>
    [Fact]
    public async Task Selecting_a_listed_stage_keeps_the_search()
    {
        // Arrange
        var viewModel = CreateViewModel();
        viewModel.ShowProgress(CreateResult(caught: [1, 2, 3], seen: [1, 2, 3]));
        await viewModel.GameIndexApplied;
        viewModel.Filters.SearchText = "saur";

        // Act
        viewModel.SelectEvolutionStage(3);

        // Assert
        Assert.Equal("saur", viewModel.Filters.SearchText);
        Assert.False(viewModel.CanUndo);
    }

    /// <summary>
    /// Verifies that a seen species hides the Evolution tab until "Show all species data" is on.
    /// </summary>
    [Fact]
    public async Task Seen_species_hides_evolution_tab_without_all_species_data()
    {
        // Arrange
        var viewModel = CreateViewModel();

        // Act
        viewModel.ShowProgress(CreateResult(caught: [], seen: [1]));
        await viewModel.GameIndexApplied;
        viewModel.SelectedSpecies = viewModel.Species.Single(row => row.SpeciesId == 1);

        // Assert
        Assert.DoesNotContain(viewModel.DetailTabs, option => option.Tab == SpeciesDetailTab.Evolution);
        Assert.Null(viewModel.SelectedSpeciesEvolution);
    }

    /// <summary>
    /// Verifies that conditions with an item, a move, a move type, or another species name it.
    /// </summary>
    [Fact]
    public void Conditions_name_items_moves_and_species()
    {
        // Arrange
        string GetName(int speciesId) => speciesId == 223 ? "Remoraid" : "?";
        var culture = CultureInfo.InvariantCulture;

        // Act
        var item = SpeciesEvolutionViewModel.FormatCondition(new EvolutionCondition(EvolutionTrigger.UseItem, ItemName: "Thunder Stone"), GetName, culture);
        var move = SpeciesEvolutionViewModel.FormatCondition(new EvolutionCondition(EvolutionTrigger.LevelKnowingMove, MoveName: "Mimic"), GetName, culture);
        var party = SpeciesEvolutionViewModel.FormatCondition(new EvolutionCondition(EvolutionTrigger.LevelWithPartySpecies, OtherSpeciesId: 223), GetName, culture);
        var levelUp = SpeciesEvolutionViewModel.FormatCondition(new EvolutionCondition(EvolutionTrigger.Level), GetName, culture);
        var moveType = SpeciesEvolutionViewModel.FormatCondition(
            new EvolutionCondition(EvolutionTrigger.AffectionKnowingMoveType, MoveType: PokemonType.Fairy), GetName, culture);

        // Assert
        Assert.Equal(string.Format(culture, UiText.Get("EvolutionUseItem"), "Thunder Stone"), item);
        Assert.Equal(string.Format(culture, UiText.Get("EvolutionLevelKnowingMove"), "Mimic"), move);
        Assert.Equal(string.Format(culture, UiText.Get("EvolutionLevelWithPartySpecies"), "Remoraid"), party);
        Assert.Equal(UiText.Get("EvolutionLevelUp"), levelUp);
        Assert.Equal(string.Format(culture, UiText.Get("EvolutionAffectionKnowingMoveType"), UiText.Get("TypeFairy")), moveType);
    }

    private static MainWindowViewModel CreateViewModel()
    {
        var names = Substitute.For<ISpeciesNameProvider>();
        names.GetName(1).Returns("Bulbasaur");
        names.GetName(2).Returns("Ivysaur");
        names.GetName(3).Returns("Venusaur");
        var gameDataProvider = Substitute.For<ISpeciesGameDataProvider>();
        gameDataProvider.GetEvolutionChain(Arg.Any<int>(), GameFamily.BlackWhite, Arg.Any<string>()).Returns(BulbasaurFamily);
        return new MainWindowViewModel(names, gameDataProvider: gameDataProvider);
    }

    private static SaveFileReadResult CreateResult(int[] caught, int[] seen) => new(
        SaveFileKind.NintendoDs,
        new PokedexProgress(seen.Length, caught.Length, 3, seen.ToHashSet(), caught.ToHashSet()),
        GameFamily.BlackWhite);
}
