using FullDex.Application;
using Xunit;

namespace FullDex.Desktop.Tests.Unit;

/// <summary>
/// Verifies how the catch planner's region map marks each place by its number of missing species.
/// </summary>
public sealed class MissingSpeciesMapTests
{
    private const int ViridianForest = 1;
    private const int MtMoon = 2;
    private const int RockTunnel = 3;
    private const int Route3 = 4;

    private static readonly RegionMap Kanto = new(100, 100, [], []);

    /// <summary>
    /// Verifies that one missing species marks a place faintly, two to four in the accent, and five or more brightly.
    /// </summary>
    [Fact]
    public void Marks_places_by_their_number_of_missing_species()
    {
        // Arrange
        var map = new MissingSpeciesMap(
            Kanto,
            [CreatePlace("Viridian Forest", ViridianForest, [10]), CreatePlace("Mt. Moon", MtMoon, [41, 46, 74]), CreatePlace("Rock Tunnel", RockTunnel, [41, 66, 74, 95, 104])],
            SelectedPlace: null);

        // Act
        var marks = new[] { ViridianForest, MtMoon, RockTunnel, Route3 }.Select(locationId => map.GetMark([locationId])).ToArray();

        // Assert
        Assert.Equal([RegionMapMark.Few, RegionMapMark.Some, RegionMapMark.Many, RegionMapMark.None], marks);
    }

    /// <summary>
    /// Verifies that a stop shared by several places counts each missing species once and selects the place with the
    /// most.
    /// </summary>
    [Fact]
    public void A_shared_stop_counts_each_species_once_and_finds_the_fullest_place()
    {
        // Arrange
        var mtMoon = CreatePlace("Mt. Moon", MtMoon, [41, 46, 74]);
        var map = new MissingSpeciesMap(Kanto, [CreatePlace("Route 3", Route3, [41]), mtMoon], SelectedPlace: mtMoon);

        // Act
        var mark = map.GetMark([Route3, MtMoon]);
        var found = map.FindPlace([Route3, MtMoon]);

        // Assert
        Assert.Equal(RegionMapMark.Some, mark);
        Assert.Same(mtMoon, found);
        Assert.True(map.IsSelected([Route3, MtMoon]));
        Assert.False(map.IsSelected([Route3]));
    }

    private static MissingPlaceOption CreatePlace(string name, int locationId, int[] missing) =>
        new(new SpeciesPlace(name, [locationId], missing), missing, name);
}
