using System.Globalization;
using Avalonia;
using FullDex.Application;
using FullDex.Domain;
using NSubstitute;
using Xunit;

namespace FullDex.Desktop.Tests.Unit;

/// <summary>
/// Verifies the presentation rules of the restyled Pokédex screen: row type badges, stat bar colors, segments, and sprite scales.
/// </summary>
public sealed class PokedexScreenViewTests
{
    private const int Bulbasaur = 1;
    private const int Charmander = 4;
    private const int Squirtle = 7;

    /// <summary>
    /// Verifies that a row shows the types of a caught species only.
    /// </summary>
    [Fact]
    public void Rows_show_types_only_when_the_species_is_caught()
    {
        // Arrange
        var viewModel = CreateViewModel();

        // Act
        viewModel.ShowProgress(CreateResult(caught: [Bulbasaur], seen: [Bulbasaur, Charmander]));

        // Assert
        Assert.Equal(["GRASS", "POISON"], Row(viewModel, Bulbasaur).TypeBadges.Select(badge => badge.BadgeText));
        Assert.Empty(Row(viewModel, Charmander).TypeBadges);
        Assert.Empty(Row(viewModel, Squirtle).TypeBadges);
    }

    /// <summary>
    /// Verifies that "Show all species data" adds the types of shown species, but never of a hidden one.
    /// </summary>
    [Fact]
    public void Show_all_species_data_shows_types_of_named_species()
    {
        // Arrange
        var viewModel = CreateViewModel();
        viewModel.ShowProgress(CreateResult(caught: [Bulbasaur], seen: [Bulbasaur, Charmander]));

        // Act
        viewModel.ShowAllSpeciesData = true;

        // Assert
        Assert.Equal(["FIRE"], Row(viewModel, Charmander).TypeBadges.Select(badge => badge.BadgeText));
        Assert.Empty(Row(viewModel, Squirtle).TypeBadges);
    }

    /// <summary>
    /// Verifies that revealing unseen species shows their types while "Show all species data" is on.
    /// </summary>
    [Fact]
    public void Revealed_unseen_species_show_types_with_all_species_data()
    {
        // Arrange
        var viewModel = CreateViewModel();
        viewModel.ShowAllSpeciesData = true;
        viewModel.ShowProgress(CreateResult(caught: [Bulbasaur], seen: [Bulbasaur]));

        // Act
        viewModel.ShowUnseenSpecies = true;

        // Assert
        Assert.Equal(["WATER"], Row(viewModel, Squirtle).TypeBadges.Select(badge => badge.BadgeText));
    }

    /// <summary>
    /// Verifies that the detail card's number follows the format of the app's language.
    /// </summary>
    [Fact]
    public void Detail_number_follows_the_language_of_the_app()
    {
        // Arrange
        var row = new SpeciesStateViewModel(25, "Pikachu", SpeciesProgressState.Caught);

        // Act
        row.SetDisplayNumber(22);

        // Assert
        Assert.Equal("No. 022", row.DetailNumberText);
    }

    /// <summary>
    /// Verifies that each base stat bar takes the color of its value range.
    /// </summary>
    /// <param name="value">The base stat.</param>
    /// <param name="brushKey">The expected brush key.</param>
    [Theory]
    [InlineData(1, "PokedexStatLowBrush")]
    [InlineData(49, "PokedexStatLowBrush")]
    [InlineData(50, "PokedexStatMediumBrush")]
    [InlineData(79, "PokedexStatMediumBrush")]
    [InlineData(80, "PokedexStatHighBrush")]
    [InlineData(109, "PokedexStatHighBrush")]
    [InlineData(110, "PokedexStatTopBrush")]
    [InlineData(255, "PokedexStatTopBrush")]
    public void Stat_bars_are_colored_by_value(int value, string brushKey)
    {
        // Arrange
        var row = new SpeciesStatRow("HP", value, value.ToString(CultureInfo.InvariantCulture));

        // Act
        var key = row.BarBrushKey;

        // Assert
        Assert.Equal(brushKey, key);
    }

    /// <summary>
    /// Verifies how many of 32 segments a base stat fills, with at least one for any value.
    /// </summary>
    /// <param name="value">The base stat.</param>
    /// <param name="segments">The expected number of filled segments.</param>
    [Theory]
    [InlineData(0, 0)]
    [InlineData(1, 1)]
    [InlineData(45, 6)]
    [InlineData(128, 16)]
    [InlineData(255, 32)]
    [InlineData(300, 32)]
    public void Stat_bars_fill_segments_by_value(int value, int segments)
    {
        // Arrange
        const double maximum = 255;

        // Act
        var filled = SegmentedBar.FilledSegments(value, maximum, 32);

        // Assert
        Assert.Equal(segments, filled);
    }

    /// <summary>
    /// Verifies that sprites are scaled by the largest whole number that fits, up to the limit.
    /// </summary>
    /// <param name="width">The available width.</param>
    /// <param name="height">The available height.</param>
    /// <param name="scale">The expected scale.</param>
    [Theory]
    [InlineData(400, 190, 3)]
    [InlineData(400, 167, 2)]
    [InlineData(400, 112, 2)]
    [InlineData(400, 100, 1)]
    [InlineData(30, 30, 1)]
    [InlineData(1000, 1000, 3)]
    public void Sprites_scale_by_whole_numbers(double width, double height, int scale)
    {
        // Arrange
        var sprite = new Size(68, 56);

        // Act
        var chosen = PixelSprite.ChooseScale(sprite, new Size(width, height), maxScale: 3);

        // Assert
        Assert.Equal(scale, chosen);
    }

    private static SpeciesStateViewModel Row(MainWindowViewModel viewModel, int speciesId) =>
        viewModel.Species.Single(row => row.SpeciesId == speciesId);

    private static MainWindowViewModel CreateViewModel()
    {
        var names = Substitute.For<ISpeciesNameProvider>();
        names.GetName(Arg.Any<int>()).Returns(callInfo => $"Species {callInfo.Arg<int>()}");
        var gameDataProvider = Substitute.For<ISpeciesGameDataProvider>();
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
