using FullDex.Application;
using FullDex.Desktop.Resources;
using FullDex.Domain;
using NSubstitute;
using Xunit;

namespace FullDex.Desktop.Tests.Unit;

/// <summary>
/// Verifies that a changed save is read again quietly and that the list highlights the species caught since it was opened.
/// </summary>
public sealed class SaveReloadTests
{
    /// <summary>
    /// Verifies that a reload updates the states, keeps the selection, and highlights new catches.
    /// </summary>
    [Fact]
    public void Reload_updates_states_and_highlights_new_catches()
    {
        // Arrange
        var viewModel = CreateViewModel();
        viewModel.ShowProgress(CreateResult(caught: [1], seen: [1, 2]));
        var ivysaur = viewModel.Species.Single(row => row.SpeciesId == 2);
        viewModel.SelectedSpecies = ivysaur;

        // Act
        var newlyCaught = viewModel.ReloadProgress(CreateResult(caught: [1, 2], seen: [1, 2, 3]));

        // Assert
        Assert.Equal(1, newlyCaught);
        Assert.Same(ivysaur, viewModel.SelectedSpecies);
        Assert.Equal([false, true, false], viewModel.Species.Select(row => row.IsNewlyCaught));
        Assert.Equal(SpeciesProgressState.Seen, viewModel.Species[2].ProgressState);
        Assert.Equal(2, viewModel.CaughtCount);
        Assert.Equal(3, viewModel.ViewTotal);
        Assert.Contains(UiText.NewlyCaught, ivysaur.AccessibleName, StringComparison.Ordinal);
    }

    /// <summary>
    /// Verifies that the highlight stays through later reloads that catch nothing new.
    /// </summary>
    [Fact]
    public void Highlight_stays_through_later_reloads()
    {
        // Arrange
        var viewModel = CreateViewModel();
        viewModel.ShowProgress(CreateResult(caught: [], seen: [1]));
        viewModel.ReloadProgress(CreateResult(caught: [1], seen: [1]));

        // Act
        var newlyCaught = viewModel.ReloadProgress(CreateResult(caught: [1], seen: [1, 2]));

        // Assert
        Assert.Equal(0, newlyCaught);
        Assert.True(viewModel.Species[0].IsNewlyCaught);
    }

    /// <summary>
    /// Verifies that a reload keeps the search text and the state filter.
    /// </summary>
    [Fact]
    public void Reload_keeps_search_and_filter()
    {
        // Arrange
        var viewModel = CreateViewModel();
        viewModel.ShowProgress(CreateResult(caught: [1], seen: [1, 2, 3]));
        viewModel.Filters.SelectedStateFilter = viewModel.Filters.StateFilters.Single(option => option.Filter == SpeciesStateFilter.Caught);
        viewModel.Filters.SearchText = "saur";

        // Act
        viewModel.ReloadProgress(CreateResult(caught: [1, 3], seen: [1, 2, 3]));

        // Assert
        Assert.Equal("saur", viewModel.Filters.SearchText);
        Assert.Equal([1, 3], viewModel.VisibleSpecies.Select(row => row.SpeciesId));
    }

    /// <summary>
    /// Verifies that a save of another game replaces the list without highlights.
    /// </summary>
    [Fact]
    public void Save_of_another_game_loads_as_a_new_save()
    {
        // Arrange
        var viewModel = CreateViewModel();
        viewModel.ShowProgress(CreateResult(caught: [], seen: [1]));
        var firstRows = viewModel.Species;

        // Act
        var newlyCaught = viewModel.ReloadProgress(CreateResult(caught: [1], seen: [1], GameFamily.Black2White2));

        // Assert
        Assert.Equal(0, newlyCaught);
        Assert.NotSame(firstRows, viewModel.Species);
        Assert.DoesNotContain(viewModel.Species, row => row.IsNewlyCaught);
    }

    /// <summary>
    /// Verifies that opening a save clears the highlights.
    /// </summary>
    [Fact]
    public void Opening_a_save_clears_highlights()
    {
        // Arrange
        var viewModel = CreateViewModel();
        viewModel.ShowProgress(CreateResult(caught: [], seen: [1]));
        viewModel.ReloadProgress(CreateResult(caught: [1], seen: [1]));

        // Act
        viewModel.ShowProgress(CreateResult(caught: [1], seen: [1]));

        // Assert
        Assert.DoesNotContain(viewModel.Species, row => row.IsNewlyCaught);
    }

    /// <summary>
    /// Verifies that the reloader retries a read that fails, as when an emulator is still writing the save.
    /// </summary>
    [Fact]
    public async Task Reloader_retries_until_a_read_succeeds()
    {
        // Arrange
        var expected = CreateResult(caught: [1], seen: [1]);
        var reads = 0;
        var reloader = new SaveFileReloader(
            _ => Task.FromResult(++reads switch
            {
                1 => null,
                2 => SaveFileReadOutcome.Failure(SaveFileDiagnosticKind.MalformedFile),
                _ => SaveFileReadOutcome.Success(expected)
            }),
            attempts: 4,
            TimeSpan.Zero);

        // Act
        var result = await reloader.ReloadAsync(TestContext.Current.CancellationToken);

        // Assert
        Assert.Same(expected, result);
        Assert.Equal(3, reads);
    }

    /// <summary>
    /// Verifies that the reloader gives up after its attempts.
    /// </summary>
    [Fact]
    public async Task Reloader_gives_up_after_its_attempts()
    {
        // Arrange
        var reads = 0;
        var reloader = new SaveFileReloader(
            _ =>
            {
                reads++;
                return Task.FromResult<SaveFileReadOutcome?>(SaveFileReadOutcome.Failure(SaveFileDiagnosticKind.MalformedFile));
            },
            attempts: 3,
            TimeSpan.Zero);

        // Act
        var result = await reloader.ReloadAsync(TestContext.Current.CancellationToken);

        // Assert
        Assert.Null(result);
        Assert.Equal(3, reads);
    }

    private static MainWindowViewModel CreateViewModel()
    {
        var names = Substitute.For<ISpeciesNameProvider>();
        names.GetName(1).Returns("Bulbasaur");
        names.GetName(2).Returns("Ivysaur");
        names.GetName(3).Returns("Venusaur");
        return new MainWindowViewModel(names);
    }

    private static SaveFileReadResult CreateResult(int[] caught, int[] seen, GameFamily family = GameFamily.BlackWhite) => new(
        SaveFileKind.NintendoDs,
        new PokedexProgress(seen.Length, caught.Length, 3, seen.ToHashSet(), caught.ToHashSet()),
        family);
}
