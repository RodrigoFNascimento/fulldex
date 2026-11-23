using FullDex.Application;
using FullDex.Domain;
using Xunit;

namespace FullDex.Infrastructure.Tests;

/// <summary>
/// Tests the species locations built from the PKHeX.Core encounter tables.
/// </summary>
public sealed class PkhexLocationTests
{
    /// <summary>Verifies that wild areas are grouped by area and method with their level range.</summary>
    [Fact]
    public void Wild_areas_are_grouped_with_level_range()
    {
        // Arrange
        var provider = new PkhexSpeciesGameDataProvider();

        // Act
        var locations = provider.GetLocations(25, GameFamily.FireRedLeafGreen, "en")!;

        // Assert
        Assert.Contains(new SpeciesLocation("Viridian Forest", EncounterMethod.Walking, 3, 5, [], 126), locations);
        Assert.Contains(new SpeciesLocation("Power Plant", EncounterMethod.Walking, 22, 26, [], 142), locations);
        Assert.Single(locations, location => location.AreaName == "Viridian Forest");
    }

    /// <summary>Verifies that eggs, pre-evolutions, events, and other games are left out.</summary>
    [Fact]
    public void Eggs_events_and_other_games_are_left_out()
    {
        // Arrange
        var provider = new PkhexSpeciesGameDataProvider();

        // Act
        var pikachu = provider.GetLocations(25, GameFamily.HeartGoldSoulSilver, "en")!;
        var magikarp = provider.GetLocations(129, GameFamily.Black2White2, "en")!;

        // Assert
        Assert.DoesNotContain(pikachu, location => location.AreaName is "Pokéwalker" or "Route 34");
        Assert.DoesNotContain(magikarp, location => location.AreaName == "Entree Forest");
        Assert.Contains(magikarp, location => location.AreaName == "Marvelous Bridge" && location.Method == EncounterMethod.Special);
    }

    /// <summary>Verifies that an encounter found in only some games of the save's pair names those games.</summary>
    [Fact]
    public void Version_exclusive_encounters_name_their_games()
    {
        // Arrange
        var provider = new PkhexSpeciesGameDataProvider();

        // Act
        var ekans = provider.GetLocations(23, GameFamily.FireRedLeafGreen, "en")!;

        // Assert
        Assert.NotEmpty(ekans);
        Assert.All(ekans, location => Assert.Equal(["FireRed"], location.VersionNames));
    }

    /// <summary>Verifies that the save's single game limits the locations to that game's encounters.</summary>
    [Fact]
    public void Save_game_keeps_only_its_own_encounters()
    {
        // Arrange
        var provider = new PkhexSpeciesGameDataProvider();

        // Act
        var gothitaInWhite2 = provider.GetLocations(574, GameFamily.Black2White2, "en", SaveGame.White2)!;
        var solosisInWhite2 = provider.GetLocations(577, GameFamily.Black2White2, "en", SaveGame.White2)!;

        // Assert
        Assert.Empty(gothitaInWhite2);
        Assert.NotEmpty(solosisInWhite2);
        Assert.All(solosisInWhite2, location => Assert.Empty(location.VersionNames));
    }

    /// <summary>Verifies that fishing methods and the requested language are used.</summary>
    [Fact]
    public void Fishing_methods_and_language()
    {
        // Arrange
        var provider = new PkhexSpeciesGameDataProvider();

        // Act
        var magikarp = provider.GetLocations(129, GameFamily.HeartGoldSoulSilver, "es")!;

        // Assert
        Assert.Contains(magikarp, location => location.Method == EncounterMethod.OldRod && location.AreaName == "Pueblo Primavera");
    }

    /// <summary>Verifies that a species that can't be found has no locations, and one outside the game has none at all.</summary>
    [Fact]
    public void Missing_species_have_no_locations()
    {
        // Arrange
        var provider = new PkhexSpeciesGameDataProvider();

        // Act
        var ivysaur = provider.GetLocations(2, GameFamily.BlackWhite, "en");
        var outside = provider.GetLocations(494, GameFamily.RubySapphireEmerald, "en");

        // Assert
        Assert.NotNull(ivysaur);
        Assert.Empty(ivysaur);
        Assert.Null(outside);
    }
}
