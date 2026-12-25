using FullDex.Application;
using FullDex.Domain;
using NSubstitute;
using Xunit;

namespace FullDex.Desktop.Tests.Unit;

/// <summary>
/// Verifies the filter chips that the list toolbar adds and removes.
/// </summary>
public sealed class FilterChipViewTests
{
    /// <summary>
    /// Verifies that adding a filter shows its chip and takes it out of the Filter menu.
    /// </summary>
    [Fact]
    public void Adding_a_filter_shows_its_chip()
    {
        // Arrange
        var viewModel = CreateViewModel();
        var offeredBefore = viewModel.Filters.CanAddGenerationFilter;

        // Act
        viewModel.Filters.AddFilter(SpeciesFilterChip.Generation);

        // Assert
        Assert.True(offeredBefore);
        Assert.True(viewModel.Filters.ShowsGenerationChip);
        Assert.False(viewModel.Filters.CanAddGenerationFilter);
        Assert.False(viewModel.Filters.CanAddFilter);
    }

    /// <summary>
    /// Verifies that a filter the save can't use is neither offered nor shown.
    /// </summary>
    [Fact]
    public void Unavailable_filter_is_not_offered()
    {
        // Arrange
        var viewModel = CreateViewModel();

        // Act
        viewModel.Filters.AddFilter(SpeciesFilterChip.Type);

        // Assert
        Assert.False(viewModel.Filters.HasTypeFilter);
        Assert.False(viewModel.Filters.CanAddTypeFilter);
        Assert.False(viewModel.Filters.ShowsTypeChip);
    }

    /// <summary>
    /// Verifies that removing a chip stops filtering the list by it.
    /// </summary>
    [Fact]
    public void Removing_a_chip_clears_its_filter()
    {
        // Arrange
        var viewModel = CreateViewModel();
        viewModel.Filters.AddFilter(SpeciesFilterChip.Generation);
        viewModel.Filters.SelectedGenerationFilter = viewModel.Filters.GenerationFilters.Single(option => option.Value == 2);
        var filteredCount = viewModel.VisibleSpecies.Count;

        // Act
        viewModel.Filters.RemoveFilter(SpeciesFilterChip.Generation);

        // Assert
        Assert.Equal(100, filteredCount);
        Assert.False(viewModel.Filters.ShowsGenerationChip);
        Assert.True(viewModel.Filters.CanAddGenerationFilter);
        Assert.Null(viewModel.Filters.SelectedGenerationFilter?.Value);
        Assert.Equal(251, viewModel.VisibleSpecies.Count);
    }

    /// <summary>
    /// Verifies that opening a save removes the chips of the previous one.
    /// </summary>
    [Fact]
    public void Opening_a_save_removes_the_chips()
    {
        // Arrange
        var viewModel = CreateViewModel();
        viewModel.Filters.AddFilter(SpeciesFilterChip.Generation);

        // Act
        viewModel.ShowProgress(CreateResult());

        // Assert
        Assert.False(viewModel.Filters.ShowsGenerationChip);
        Assert.True(viewModel.Filters.CanAddGenerationFilter);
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
