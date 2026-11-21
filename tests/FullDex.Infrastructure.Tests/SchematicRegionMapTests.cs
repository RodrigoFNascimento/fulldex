using FullDex.Domain;
using Xunit;

namespace FullDex.Infrastructure.Tests;

/// <summary>
/// Tests the schematic region maps drawn for FullDex.
/// </summary>
public sealed class SchematicRegionMapTests
{
    private const int HiddenGrotto = 143;
    private const int NaturePreserve = 147;
    private const int FirstSpecialLocation = 30000;

    /// <summary>Verifies that only Black 2 and White 2 have a map, with every town of the region.</summary>
    [Fact]
    public void Only_updated_unova_has_a_map_with_its_towns()
    {
        // Arrange
        var provider = new PkhexSpeciesGameDataProvider();

        // Act
        var unova = provider.GetRegionMap(RegionalPokedex.UpdatedUnova)!;
        var kanto = provider.GetRegionMap(RegionalPokedex.Kanto);

        // Assert
        Assert.Null(kanto);
        Assert.Equal(19, unova.Stops.Count(stop => stop.IsTown));
        Assert.All(unova.Lines, line => Assert.True(line.Points.Count >= 2));
    }

    /// <summary>
    /// Verifies that the map shows exactly the places with encounters, apart from the ones the in-game town map
    /// doesn't show and the trades that have no place.
    /// </summary>
    [Fact]
    public void Map_shows_exactly_the_places_with_encounters()
    {
        // Arrange
        var provider = new PkhexSpeciesGameDataProvider();
        var map = provider.GetRegionMap(RegionalPokedex.UpdatedUnova)!;
        var mappedPlaces = map.Lines.SelectMany(line => line.LocationIds)
            .Concat(map.Stops.Where(stop => !stop.IsTown).SelectMany(stop => stop.LocationIds))
            .ToHashSet();
        var mappedTowns = map.Stops.Where(stop => stop.IsTown).SelectMany(stop => stop.LocationIds);

        // Act
        var encounterPlaces = Enumerable.Range(1, 649)
            .SelectMany(speciesId => provider.GetLocations(speciesId, RegionalPokedex.UpdatedUnova, "en") ?? [])
            .Select(location => location.LocationId)
            .Where(id => id is not (HiddenGrotto or NaturePreserve) && id < FirstSpecialLocation)
            .ToHashSet();

        // Assert
        Assert.Empty(encounterPlaces.Except(mappedPlaces).Except(mappedTowns));
        Assert.Empty(mappedPlaces.Except(encounterPlaces));
    }
}
