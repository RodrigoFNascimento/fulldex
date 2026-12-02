using FullDex.Application;
using FullDex.Desktop;
using FullDex.Domain;
using NSubstitute;
using Xunit;

namespace FullDex.Architecture.Tests;

/// <summary>
/// Verifies the filter chips that the list toolbar adds and removes.
/// </summary>
public sealed class FilterChipViewTests
{
    /// <summary>Verifies that adding a filter shows its chip and takes it out of the Filter menu.</summary>
    [Fact]
    public void Adding_a_filter_shows_its_chip()
    {
        // Arrange
        var viewModel = CreateViewModel();
        var offeredBefore = viewModel.CanAddGenerationFilter;

        // Act
        viewModel.AddFilter(SpeciesFilterChip.Generation);
        viewModel.AddFilter(SpeciesFilterChip.Owned);

        // Assert
        Assert.True(offeredBefore);
        Assert.True(viewModel.ShowsGenerationChip);
        Assert.True(viewModel.ShowsOwnedChip);
        Assert.False(viewModel.CanAddGenerationFilter);
        Assert.False(viewModel.CanAddFilter);
    }

    /// <summary>Verifies that a filter the save can't use is neither offered nor shown.</summary>
    [Fact]
    public void Unavailable_filter_is_not_offered()
    {
        // Arrange
        var viewModel = CreateViewModel();

        // Act
        viewModel.AddFilter(SpeciesFilterChip.Type);

        // Assert
        Assert.False(viewModel.HasTypeFilter);
        Assert.False(viewModel.CanAddTypeFilter);
        Assert.False(viewModel.ShowsTypeChip);
    }

    /// <summary>Verifies that removing a chip stops filtering the list by it.</summary>
    [Fact]
    public void Removing_a_chip_clears_its_filter()
    {
        // Arrange
        var viewModel = CreateViewModel();
        viewModel.AddFilter(SpeciesFilterChip.Generation);
        viewModel.SelectedGenerationFilter = viewModel.GenerationFilters.Single(option => option.Value == 2);
        var filteredCount = viewModel.VisibleSpecies.Count;

        // Act
        viewModel.RemoveFilter(SpeciesFilterChip.Generation);

        // Assert
        Assert.Equal(100, filteredCount);
        Assert.False(viewModel.ShowsGenerationChip);
        Assert.True(viewModel.CanAddGenerationFilter);
        Assert.Null(viewModel.SelectedGenerationFilter?.Value);
        Assert.Equal(251, viewModel.VisibleSpecies.Count);
    }

    /// <summary>Verifies that opening a save removes the chips of the previous one.</summary>
    [Fact]
    public void Opening_a_save_removes_the_chips()
    {
        // Arrange
        var viewModel = CreateViewModel();
        viewModel.AddFilter(SpeciesFilterChip.Generation);

        // Act
        viewModel.ShowProgress(CreateResult());

        // Assert
        Assert.False(viewModel.ShowsGenerationChip);
        Assert.True(viewModel.CanAddGenerationFilter);
    }

    // Without a game data provider the type filter is unavailable, and 251 species give a generation filter.
    private static MainWindowViewModel CreateViewModel()
    {
        var viewModel = new MainWindowViewModel(Substitute.For<ISpeciesNameProvider>()) { ShowUnseenSpecies = true };
        viewModel.ShowProgress(CreateResult());
        return viewModel;
    }

    private static SaveFileReadResult CreateResult()
    {
        var all = Enumerable.Range(1, 251).ToHashSet();
        return new SaveFileReadResult(SaveFileKind.GameBoyColor, new PokedexProgress(251, 251, 251, all, all), GameFamily.GoldSilver);
    }
}
