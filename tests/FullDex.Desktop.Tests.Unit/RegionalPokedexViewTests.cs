using FullDex.Application;
using FullDex.Desktop.Resources;
using FullDex.Domain;
using NSubstitute;
using NSubstitute.ExceptionExtensions;
using Xunit;

namespace FullDex.Desktop.Tests.Unit;

/// <summary>
/// Verifies switching the species list between the national and regional Pokédex.
/// </summary>
public sealed class RegionalPokedexViewTests
{
    /// <summary>
    /// Verifies that a save with a regional Pokédex offers National and the region, with National selected.
    /// </summary>
    [Fact]
    public void Save_with_regional_pokedex_offers_national_and_region()
    {
        // Arrange
        var viewModel = new MainWindowViewModel(CreateNameProvider(), Substitute.For<IRegionalPokedexProvider>());

        // Act
        viewModel.ShowProgress(CreateResult(GameFamily.Black2White2));

        // Assert
        Assert.True(viewModel.HasRegionalPokedex);
        Assert.Equal([null, RegionalPokedex.UpdatedUnova], viewModel.PokedexViews.Select(view => view.Pokedex));
        Assert.Null(viewModel.SelectedPokedexView?.Pokedex);
    }

    /// <summary>
    /// Verifies that every regional Pokédex of a family gets its own option, in order, after National.
    /// </summary>
    [Fact]
    public void Several_regional_pokedexes_each_get_an_option_after_national()
    {
        // Arrange
        RegionalPokedex[] regionalPokedexes = [RegionalPokedex.Kanto, RegionalPokedex.UpdatedJohto, RegionalPokedex.Hoenn];

        // Act
        var options = PokedexViewOption.Create(regionalPokedexes);

        // Assert
        Assert.Equal([null, .. regionalPokedexes.Cast<RegionalPokedex?>()], options.Select(option => option.Pokedex));
        Assert.Equal(
            [UiText.PokedexNational, UiText.RegionKanto, UiText.RegionJohto, UiText.RegionHoenn],
            options.Select(option => option.Label));
    }

    /// <summary>
    /// Verifies that an X or Y save offers National and the three Kalos Pokédexes, in game order.
    /// </summary>
    [Fact]
    public void X_and_y_offer_the_three_kalos_pokedexes()
    {
        // Arrange
        var regionalPokedexes = GameFamily.XY.GetRegionalPokedexes();

        // Act
        var options = PokedexViewOption.Create(regionalPokedexes);

        // Assert
        Assert.Equal(
            [UiText.PokedexNational, UiText.RegionCentralKalos, UiText.RegionCoastalKalos, UiText.RegionMountainKalos],
            options.Select(option => option.Label));
    }

    /// <summary>
    /// Verifies that a Sun or Moon save offers National, the Alola Pokédex, and the four island Pokédexes.
    /// </summary>
    [Fact]
    public void Sun_and_moon_offer_the_alola_and_island_pokedexes()
    {
        // Arrange
        var regionalPokedexes = GameFamily.SunMoon.GetRegionalPokedexes();

        // Act
        var options = PokedexViewOption.Create(regionalPokedexes);

        // Assert
        Assert.Equal(
            [UiText.PokedexNational, UiText.RegionAlola, UiText.RegionMelemele, UiText.RegionAkala, UiText.RegionUlaula, UiText.RegionPoni],
            options.Select(option => option.Label));
    }

    /// <summary>
    /// Verifies that an Ultra Sun or Ultra Moon save offers its updated Alola and island Pokédexes.
    /// </summary>
    [Fact]
    public void Ultra_sun_and_ultra_moon_offer_the_updated_alola_and_island_pokedexes()
    {
        // Arrange
        var regionalPokedexes = GameFamily.UltraSunUltraMoon.GetRegionalPokedexes();

        // Act
        var options = PokedexViewOption.Create(regionalPokedexes);

        // Assert
        Assert.Equal(
            [UiText.PokedexNational, UiText.RegionAlola, UiText.RegionMelemele, UiText.RegionAkala, UiText.RegionUlaula, UiText.RegionPoni],
            options.Select(option => option.Label));
        Assert.Equal(RegionalPokedex.UpdatedAlola, options[1].Pokedex);
    }

    /// <summary>
    /// Verifies that only the national Pokédex is offered when the regional Pokédex is unknown.
    /// </summary>
    [Fact]
    public void Save_without_regional_pokedex_offers_only_national()
    {
        // Arrange
        var viewModel = new MainWindowViewModel(CreateNameProvider(), Substitute.For<IRegionalPokedexProvider>());

        // Act
        viewModel.ShowProgress(CreateResult(family: null));

        // Assert
        Assert.False(viewModel.HasRegionalPokedex);
        Assert.Single(viewModel.PokedexViews);
    }

    /// <summary>
    /// Verifies that the regional view lists its species in regional order, numbers, and counts.
    /// </summary>
    [Fact]
    public async Task Regional_view_shows_regional_order_numbers_and_counts()
    {
        // Arrange
        var provider = Substitute.For<IRegionalPokedexProvider>();
        provider.GetEntriesAsync(RegionalPokedex.UpdatedUnova, Arg.Any<CancellationToken>())
            .Returns(new ValueTask<IReadOnlyList<RegionalPokedexEntry>>(
            [
                new RegionalPokedexEntry(0, 4),
                new RegionalPokedexEntry(1, 2),
                new RegionalPokedexEntry(2, 999)
            ]));
        var viewModel = new MainWindowViewModel(CreateNameProvider(), provider);
        viewModel.ShowProgress(CreateResult(GameFamily.Black2White2));

        // Act
        viewModel.SelectedPokedexView = viewModel.PokedexViews[1];
        await viewModel.PokedexViewChange;

        // Assert
        Assert.Equal([4, 2], viewModel.VisibleSpecies.Select(row => row.SpeciesId));
        Assert.Equal(["000", "001"], viewModel.VisibleSpecies.Select(row => row.NumberText));
        Assert.Equal(1, viewModel.CaughtCount);
        Assert.Equal(2, viewModel.SeenCount);
        Assert.Equal(2, viewModel.ViewTotal);
    }

    /// <summary>
    /// Verifies that a number search matches the regional number in the regional view.
    /// </summary>
    [Fact]
    public async Task Number_search_uses_regional_numbers_in_regional_view()
    {
        // Arrange
        var provider = Substitute.For<IRegionalPokedexProvider>();
        provider.GetEntriesAsync(RegionalPokedex.Hoenn, Arg.Any<CancellationToken>())
            .Returns(new ValueTask<IReadOnlyList<RegionalPokedexEntry>>(
            [
                new RegionalPokedexEntry(1, 3),
                new RegionalPokedexEntry(2, 1)
            ]));
        var viewModel = new MainWindowViewModel(CreateNameProvider(), provider);
        viewModel.ShowProgress(CreateResult(GameFamily.RubySapphireEmerald));
        viewModel.SelectedPokedexView = viewModel.PokedexViews[1];
        await viewModel.PokedexViewChange;

        // Act
        viewModel.Filters.SearchText = "1";

        // Assert
        Assert.Equal([3], viewModel.VisibleSpecies.Select(row => row.SpeciesId));
    }

    /// <summary>
    /// Verifies that switching back to National restores national numbers and every species.
    /// </summary>
    [Fact]
    public async Task Switching_back_to_national_restores_national_numbers()
    {
        // Arrange
        var provider = Substitute.For<IRegionalPokedexProvider>();
        provider.GetEntriesAsync(RegionalPokedex.Hoenn, Arg.Any<CancellationToken>())
            .Returns(new ValueTask<IReadOnlyList<RegionalPokedexEntry>>([new RegionalPokedexEntry(1, 3)]));
        var viewModel = new MainWindowViewModel(CreateNameProvider(), provider);
        viewModel.ShowProgress(CreateResult(GameFamily.RubySapphireEmerald));
        viewModel.SelectedPokedexView = viewModel.PokedexViews[1];
        await viewModel.PokedexViewChange;

        // Act
        viewModel.SelectedPokedexView = viewModel.PokedexViews[0];
        await viewModel.PokedexViewChange;

        // Assert
        Assert.Equal([1, 2, 3, 4], viewModel.VisibleSpecies.Select(row => row.SpeciesId));
        Assert.Equal("003", viewModel.Species[2].NumberText);
    }

    /// <summary>
    /// Verifies that unavailable numbering falls back to National and explains why in the status bar.
    /// </summary>
    [Fact]
    public async Task Unavailable_numbering_falls_back_to_national()
    {
        // Arrange
        var provider = Substitute.For<IRegionalPokedexProvider>();
        provider.GetEntriesAsync(Arg.Any<RegionalPokedex>(), Arg.Any<CancellationToken>())
            .Throws(new RegionalPokedexUnavailableException("offline"));
        var viewModel = new MainWindowViewModel(CreateNameProvider(), provider);
        viewModel.ShowProgress(CreateResult(GameFamily.FireRedLeafGreen));

        // Act
        viewModel.SelectedPokedexView = viewModel.PokedexViews[1];
        await viewModel.PokedexViewChange;

        // Assert
        Assert.Null(viewModel.SelectedPokedexView?.Pokedex);
        Assert.Equal(4, viewModel.VisibleSpecies.Count);
        Assert.Equal(UiText.RegionalPokedexUnavailable, viewModel.StatusMessage);
    }

    private static ISpeciesNameProvider CreateNameProvider()
    {
        var nameProvider = Substitute.For<ISpeciesNameProvider>();
        nameProvider.GetName(Arg.Any<int>()).Returns(callInfo => $"Species {callInfo.Arg<int>()}");
        return nameProvider;
    }

    private static SaveFileReadResult CreateResult(GameFamily? family)
    {
        var seen = new HashSet<int> { 1, 2, 4 };
        var caught = new HashSet<int> { 4 };
        var progress = new PokedexProgress(seen.Count, caught.Count, 4, seen, caught);
        return new SaveFileReadResult(SaveFileKind.NintendoDs, progress, family);
    }
}
