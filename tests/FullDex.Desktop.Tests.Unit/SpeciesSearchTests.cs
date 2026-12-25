using FullDex.Application;
using FullDex.Domain;
using NSubstitute;
using Xunit;

namespace FullDex.Desktop.Tests.Unit;

/// <summary>
/// Verifies species search and state filtering in the species list.
/// </summary>
public sealed class SpeciesSearchTests
{
    /// <summary>
    /// Verifies that a name query matches part of a name, ignoring case and accents.
    /// </summary>
    [Fact]
    public void Name_query_matches_partial_name_ignoring_case_and_accents()
    {
        // Arrange
        var rows = new[]
        {
            new SpeciesStateViewModel(669, "Flabébé", SpeciesProgressState.Caught),
            new SpeciesStateViewModel(25, "Pikachu", SpeciesProgressState.Caught)
        };

        // Act
        var matches = SpeciesSearch.Filter(rows, "  FLABE ", SpeciesStateFilter.All);

        // Assert
        Assert.Equal([669], matches.Select(row => row.SpeciesId));
    }

    /// <summary>
    /// Verifies that a numeric query, with or without a leading number sign, matches that exact number.
    /// </summary>
    [Theory]
    [InlineData("25")]
    [InlineData("025")]
    [InlineData("#25")]
    public void Number_query_matches_exact_species_number(string query)
    {
        // Arrange
        var rows = new[]
        {
            new SpeciesStateViewModel(25, "Pikachu", SpeciesProgressState.Seen),
            new SpeciesStateViewModel(125, "Electabuzz", SpeciesProgressState.Seen),
            new SpeciesStateViewModel(250, "Ho-Oh", SpeciesProgressState.Seen)
        };

        // Act
        var matches = SpeciesSearch.Filter(rows, query, SpeciesStateFilter.All);

        // Assert
        Assert.Equal([25], matches.Select(row => row.SpeciesId));
    }

    /// <summary>
    /// Verifies that a name search can't find a species whose name is hidden.
    /// </summary>
    [Fact]
    public void Name_query_does_not_match_hidden_unseen_names()
    {
        // Arrange
        var hidden = new SpeciesStateViewModel(610, "Axew", SpeciesProgressState.NotSeen);
        var revealed = new SpeciesStateViewModel(611, "Fraxure", SpeciesProgressState.NotSeen);
        revealed.SetRevealed(true);

        // Act
        var matches = SpeciesSearch.Filter([hidden, revealed], "xu", SpeciesStateFilter.All);
        var hiddenMatches = SpeciesSearch.Filter([hidden], "axew", SpeciesStateFilter.All);

        // Assert
        Assert.Equal([611], matches.Select(row => row.SpeciesId));
        Assert.Empty(hiddenMatches);
    }

    /// <summary>
    /// Verifies that each state filter keeps only species in that state.
    /// </summary>
    [Theory]
    [InlineData(nameof(SpeciesStateFilter.All), new[] { 1, 2, 3 })]
    [InlineData(nameof(SpeciesStateFilter.Caught), new[] { 1 })]
    [InlineData(nameof(SpeciesStateFilter.Seen), new[] { 2 })]
    [InlineData(nameof(SpeciesStateFilter.NotSeen), new[] { 3 })]
    public void State_filter_keeps_species_in_that_state(string filterName, int[] expectedIds)
    {
        // Arrange
        var filter = Enum.Parse<SpeciesStateFilter>(filterName);
        var rows = new[]
        {
            new SpeciesStateViewModel(1, "Bulbasaur", SpeciesProgressState.Caught),
            new SpeciesStateViewModel(2, "Ivysaur", SpeciesProgressState.Seen),
            new SpeciesStateViewModel(3, "Venusaur", SpeciesProgressState.NotSeen)
        };

        // Act
        var matches = SpeciesSearch.Filter(rows, null, filter);

        // Assert
        Assert.Equal(expectedIds, matches.Select(row => row.SpeciesId));
    }

    /// <summary>
    /// Verifies that searching keeps the selected species when it still matches.
    /// </summary>
    [Fact]
    public void Search_keeps_selection_when_it_still_matches()
    {
        // Arrange
        var viewModel = CreateLoadedViewModel(caught: [1, 3], seen: [1, 2, 3]);
        viewModel.SelectedSpecies = viewModel.Species[2];

        // Act
        viewModel.Filters.SelectedStateFilter = viewModel.Filters.StateFilters.Single(option => option.Filter == SpeciesStateFilter.Caught);

        // Assert
        Assert.Equal([1, 3], viewModel.VisibleSpecies.Select(row => row.SpeciesId));
        Assert.Same(viewModel.Species[2], viewModel.SelectedSpecies);
    }

    /// <summary>
    /// Verifies that searching selects the first match when the selected species no longer matches.
    /// </summary>
    [Fact]
    public void Search_selects_first_match_when_selection_is_filtered_out()
    {
        // Arrange
        var viewModel = CreateLoadedViewModel(caught: [], seen: [1, 2, 3]);

        // Act
        viewModel.Filters.SearchText = "Species 2";

        // Assert
        Assert.Equal([2], viewModel.VisibleSpecies.Select(row => row.SpeciesId));
        Assert.Same(viewModel.Species[1], viewModel.SelectedSpecies);
        Assert.False(viewModel.HasNoMatches);
    }

    /// <summary>
    /// Verifies that a search with no results clears the selection and reports no matches.
    /// </summary>
    [Fact]
    public void Search_without_results_reports_no_matches()
    {
        // Arrange
        var viewModel = CreateLoadedViewModel(caught: [], seen: [1, 2, 3]);

        // Act
        viewModel.Filters.SearchText = "Missingno";

        // Assert
        Assert.Empty(viewModel.VisibleSpecies);
        Assert.Null(viewModel.SelectedSpecies);
        Assert.True(viewModel.HasNoMatches);
    }

    /// <summary>
    /// Verifies that showing unseen species makes their names searchable.
    /// </summary>
    [Fact]
    public void Showing_unseen_species_makes_their_names_searchable()
    {
        // Arrange
        var viewModel = CreateLoadedViewModel(caught: [], seen: [1]);
        viewModel.Filters.SearchText = "Species 2";
        var hiddenMatchCount = viewModel.VisibleSpecies.Count;

        // Act
        viewModel.ShowUnseenSpecies = true;

        // Assert
        Assert.Equal(0, hiddenMatchCount);
        Assert.Equal([2], viewModel.VisibleSpecies.Select(row => row.SpeciesId));
    }

    private static MainWindowViewModel CreateLoadedViewModel(int[] caught, int[] seen)
    {
        var nameProvider = Substitute.For<ISpeciesNameProvider>();
        nameProvider.GetName(Arg.Any<int>()).Returns(callInfo => $"Species {callInfo.Arg<int>()}");
        var viewModel = new MainWindowViewModel(nameProvider);
        var progress = new PokedexProgress(seen.Length, caught.Length, 3, seen.ToHashSet(), caught.ToHashSet());
        viewModel.ShowProgress(new SaveFileReadResult(SaveFileKind.NintendoDs, progress));
        return viewModel;
    }
}
