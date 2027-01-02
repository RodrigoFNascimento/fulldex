using FullDex.Application;
using FullDex.Domain;
using Xunit;

namespace FullDex.Infrastructure.Tests.Integration;

/// <summary>
/// Tests the species locations built from the PKHeX.Core encounter tables.
/// </summary>
public sealed class PkhexLocationTests
{
    /// <summary>
    /// Verifies that wild areas are grouped by area and method with their level range.
    /// </summary>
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

    /// <summary>
    /// Verifies that eggs, pre-evolutions, events, and other games are left out.
    /// </summary>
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

    /// <summary>
    /// Verifies that an encounter found in only some games of the save's pair names those games.
    /// </summary>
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
        Assert.All(ekans, location => Assert.Equal([SaveGame.FireRed], location.Games));
    }

    /// <summary>
    /// Verifies that a game the player chose for a save that doesn't record it limits the locations to that game.
    /// </summary>
    [Fact]
    public void A_chosen_game_keeps_only_its_own_encounters()
    {
        // Arrange
        var provider = new PkhexSpeciesGameDataProvider();

        // Act
        var ekansInLeafGreen = provider.GetLocations(23, GameFamily.FireRedLeafGreen, "en", SaveGame.LeafGreen)!;
        var ekansInFireRed = provider.GetLocations(23, GameFamily.FireRedLeafGreen, "en", SaveGame.FireRed)!;
        var lugiaInSoulSilver = provider.GetLocations(249, GameFamily.HeartGoldSoulSilver, "en", SaveGame.SoulSilver)!;

        // Assert
        Assert.Empty(ekansInLeafGreen);
        Assert.NotEmpty(ekansInFireRed);
        Assert.All(ekansInFireRed, location => Assert.Empty(location.Games));
        Assert.Contains(lugiaInSoulSilver, location => location.Method == EncounterMethod.Special);
    }

    /// <summary>
    /// Verifies that a place only an event item opens is told apart from a gift, unlike a story encounter.
    /// </summary>
    [Fact]
    public void Places_that_only_an_event_item_opens_are_told_apart()
    {
        // Arrange
        var provider = new PkhexSpeciesGameDataProvider();

        // Act
        var lugia = provider.GetLocations(249, GameFamily.FireRedLeafGreen, "en")!;
        var mewtwo = provider.GetLocations(150, GameFamily.FireRedLeafGreen, "en")!;
        var deoxys = provider.GetLocations(386, GameFamily.OmegaRubyAlphaSapphire, "en")!;
        var victini = provider.GetLocations(494, GameFamily.BlackWhite, "en")!;

        // Assert
        Assert.Contains(lugia, location => location.LocationId == 174 && location.Method == EncounterMethod.EventItem);
        Assert.Contains(mewtwo, location => location.AreaName == "Cerulean Cave" && location.Method == EncounterMethod.Special);
        Assert.Contains(deoxys, location => location.AreaName == "Sky Pillar" && location.Method == EncounterMethod.Special);
        Assert.All(victini, location => Assert.Equal(EncounterMethod.EventItem, location.Method));
    }

    /// <summary>
    /// Verifies which species the bundled event distributions give to each generation's games.
    /// </summary>
    [Theory]
    [InlineData(151, GameFamily.RedBlue, true)]
    [InlineData(251, GameFamily.Crystal, false)]
    [InlineData(490, GameFamily.DiamondPearl, true)]
    [InlineData(399, GameFamily.DiamondPearl, false)]
    [InlineData(720, GameFamily.UltraSunUltraMoon, true)]
    public void Events_follow_the_bundled_distributions(int speciesId, GameFamily game, bool expected)
    {
        // Arrange
        var provider = new PkhexSpeciesGameDataProvider();

        // Act
        var hasEvent = provider.HasEvent(speciesId, game);

        // Assert
        Assert.Equal(expected, hasEvent);
    }

    /// <summary>
    /// Verifies which species a game gives only in ways that can't be shiny. Eggs and earlier stages count, a species the
    /// game doesn't give isn't locked, and the games before Generation V lock none.
    /// </summary>
    [Theory]
    [InlineData(150, GameFamily.XY, null, true)]
    [InlineData(6, GameFamily.XY, null, false)]
    [InlineData(25, GameFamily.XY, null, false)]
    [InlineData(249, GameFamily.XY, null, false)]
    [InlineData(643, GameFamily.BlackWhite, null, true)]
    [InlineData(643, GameFamily.BlackWhite, SaveGame.Black, true)]
    [InlineData(643, GameFamily.BlackWhite, SaveGame.White, false)]
    [InlineData(790, GameFamily.SunMoon, null, true)]
    [InlineData(791, GameFamily.SunMoon, null, true)]
    [InlineData(38, GameFamily.SunMoon, null, false)]
    [InlineData(150, GameFamily.FireRedLeafGreen, null, false)]
    [InlineData(810, GameFamily.UltraSunUltraMoon, null, false)]
    public void Shiny_locks_follow_the_encounters_of_the_game(int speciesId, GameFamily game, SaveGame? saveGame, bool expected)
    {
        // Arrange
        var provider = new PkhexSpeciesGameDataProvider();

        // Act
        var isLocked = provider.IsShinyLocked(speciesId, game, saveGame);

        // Assert
        Assert.Equal(expected, isLocked);
    }

    /// <summary>
    /// Verifies that the save's single game limits the locations to that game's encounters.
    /// </summary>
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

    /// <summary>
    /// Verifies that fishing methods and the requested language are used.
    /// </summary>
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

    /// <summary>
    /// Verifies that X and Y slots are told apart by method: walking, surfing, Rock Smash, and each rod.
    /// </summary>
    [Fact]
    public void X_and_y_slots_follow_their_method()
    {
        // Arrange
        var provider = new PkhexSpeciesGameDataProvider();

        // Act
        var magikarp = provider.GetLocations(129, GameFamily.XY, "en")!;
        var goldeen = provider.GetLocations(118, GameFamily.XY, "en")!;
        var gyarados = provider.GetLocations(130, GameFamily.XY, "en")!;
        var marill = provider.GetLocations(183, GameFamily.XY, "en")!;
        var dwebble = provider.GetLocations(557, GameFamily.XY, "en", SaveGame.Y)!;
        var caterpie = provider.GetLocations(10, GameFamily.XY, "en")!;

        // Assert
        Assert.Contains(new SpeciesLocation("Route 3 (Ouvert Way)", EncounterMethod.OldRod, 15, 15, [], 16), magikarp);
        Assert.Contains(goldeen, location => location.AreaName == "Route 3 (Ouvert Way)" && location.Method == EncounterMethod.GoodRod);
        Assert.Contains(gyarados, location => location.AreaName == "Route 3 (Ouvert Way)" && location.Method == EncounterMethod.SuperRod);
        Assert.Contains(marill, location => location.AreaName == "Route 3 (Ouvert Way)" && location.Method == EncounterMethod.Surfing);
        Assert.Contains(dwebble, location => location.AreaName == "Ambrette Town" && location.Method == EncounterMethod.RockSmash);
        Assert.Contains(new SpeciesLocation("Santalune Forest", EncounterMethod.Walking, 2, 3, [], 14), caterpie);
    }

    /// <summary>
    /// Verifies that X and Y hordes and ambushes are listed, and the Friend Safari is left out.
    /// </summary>
    [Fact]
    public void X_and_y_list_hordes_and_ambushes_without_the_friend_safari()
    {
        // Arrange
        var provider = new PkhexSpeciesGameDataProvider();

        // Act
        var ekans = provider.GetLocations(23, GameFamily.XY, "en")!;
        var ferroseed = provider.GetLocations(597, GameFamily.XY, "en")!;

        // Assert
        Assert.Contains(ekans, location => location.AreaName == "Route 14 (Laverre Nature Trail)" && location.Method == EncounterMethod.Horde);
        Assert.Contains(new SpeciesLocation("Glittering Cave", EncounterMethod.Ambush, 15, 17, [], 132), ferroseed);
        Assert.DoesNotContain(ferroseed, location => location.AreaName == "Friend Safari");
    }

    /// <summary>
    /// Verifies that X and Y gifts and legendary encounters are listed, limited to the save's game.
    /// </summary>
    [Fact]
    public void X_and_y_list_special_encounters_of_the_save_game()
    {
        // Arrange
        var provider = new PkhexSpeciesGameDataProvider();

        // Act
        var xerneasInX = provider.GetLocations(716, GameFamily.XY, "en", SaveGame.X)!;
        var xerneasInY = provider.GetLocations(716, GameFamily.XY, "en", SaveGame.Y)!;
        var lapras = provider.GetLocations(131, GameFamily.XY, "en")!;

        // Assert
        Assert.Contains(xerneasInX, location => location.Method == EncounterMethod.Special);
        Assert.Empty(xerneasInY);
        Assert.Contains(lapras, location => location.AreaName == "Route 12 (Fourrage Road)" && location.Method == EncounterMethod.Special);
    }

    /// <summary>
    /// Verifies that Omega Ruby and Alpha Sapphire slots follow their method, with the DexNav's hidden Pokémon apart.
    /// </summary>
    [Fact]
    public void Omega_ruby_and_alpha_sapphire_slots_follow_their_method()
    {
        // Arrange
        var provider = new PkhexSpeciesGameDataProvider();

        // Act
        var lillipup = provider.GetLocations(506, GameFamily.OmegaRubyAlphaSapphire, "en")!;
        var zigzagoon = provider.GetLocations(263, GameFamily.OmegaRubyAlphaSapphire, "en")!;
        var marill = provider.GetLocations(183, GameFamily.OmegaRubyAlphaSapphire, "en")!;
        var corphish = provider.GetLocations(341, GameFamily.OmegaRubyAlphaSapphire, "en")!;

        // Assert
        Assert.Contains(lillipup, location => location.AreaName == "Route 102" && location.Method == EncounterMethod.DexNav);
        Assert.Contains(zigzagoon, location => location.AreaName == "Route 102" && location.Method == EncounterMethod.Walking);
        Assert.Contains(zigzagoon, location => location.AreaName == "Route 102" && location.Method == EncounterMethod.Horde);
        Assert.Contains(marill, location => location.AreaName == "Route 102" && location.Method == EncounterMethod.Surfing);
        Assert.Contains(corphish, location => location.AreaName == "Route 102" && location.Method == EncounterMethod.GoodRod);
        Assert.Contains(corphish, location => location.AreaName == "Route 102" && location.Method == EncounterMethod.SuperRod);
    }

    /// <summary>
    /// Verifies that Omega Ruby and Alpha Sapphire list Rock Smash and keep each game's legendary encounter apart.
    /// </summary>
    [Fact]
    public void Omega_ruby_and_alpha_sapphire_list_rock_smash_and_their_own_legendaries()
    {
        // Arrange
        var provider = new PkhexSpeciesGameDataProvider();

        // Act
        var geodude = provider.GetLocations(74, GameFamily.OmegaRubyAlphaSapphire, "en")!;
        var groudonInOmegaRuby = provider.GetLocations(383, GameFamily.OmegaRubyAlphaSapphire, "en", SaveGame.OmegaRuby)!;
        var groudonInAlphaSapphire = provider.GetLocations(383, GameFamily.OmegaRubyAlphaSapphire, "en", SaveGame.AlphaSapphire)!;

        // Assert
        Assert.Contains(geodude, location => location.Method == EncounterMethod.RockSmash);
        Assert.Contains(groudonInOmegaRuby, location => location.Method == EncounterMethod.Special);
        Assert.DoesNotContain(groudonInAlphaSapphire, location => location.AreaName == "Cave of Origin");
    }

    /// <summary>
    /// Verifies that Sun and Moon list wild and SOS encounters of the Alolan form.
    /// </summary>
    [Fact]
    public void Sun_and_moon_list_wild_and_sos_encounters()
    {
        // Arrange
        var provider = new PkhexSpeciesGameDataProvider();

        // Act
        var rattata = provider.GetLocations(19, GameFamily.SunMoon, "en", SaveGame.Sun)!;

        // Assert
        Assert.Contains(rattata, location => location.AreaName == "Route 1 (Hau’oli Outskirts)" && location.Method == EncounterMethod.Wild);
        Assert.Contains(rattata, location => location.AreaName == "Route 1 (Hau’oli Outskirts)" && location.Method == EncounterMethod.Sos);
    }

    /// <summary>
    /// Verifies that Island Scan Pokémon are told apart from gifts and legendary encounters.
    /// </summary>
    [Fact]
    public void Sun_and_moon_list_island_scan_encounters()
    {
        // Arrange
        var provider = new PkhexSpeciesGameDataProvider();

        // Act
        var cyndaquil = provider.GetLocations(155, GameFamily.SunMoon, "en")!;
        var solgaleoInSun = provider.GetLocations(791, GameFamily.SunMoon, "en", SaveGame.Sun)!;
        var islandScan = Enumerable.Range(1, 802)
            .Where(species => provider.GetLocations(species, GameFamily.SunMoon, "en")!.Any(location => location.Method == EncounterMethod.IslandScan))
            .ToArray();

        // Assert
        Assert.Contains(new SpeciesLocation("Route 3", EncounterMethod.IslandScan, 12, 12, [], 10), cyndaquil);
        Assert.Contains(solgaleoInSun, location => location.Method == EncounterMethod.Special);
        Assert.Equal(28, islandScan.Length);
    }

    /// <summary>
    /// Verifies that Ultra Wormhole encounters and Ultra Sun and Ultra Moon's own Island Scan are told apart.
    /// </summary>
    [Fact]
    public void Ultra_sun_and_ultra_moon_list_ultra_wormholes_and_their_island_scan()
    {
        // Arrange
        var provider = new PkhexSpeciesGameDataProvider();

        // Act
        var nihilego = provider.GetLocations(793, GameFamily.UltraSunUltraMoon, "en")!;
        var groudonInUltraSun = provider.GetLocations(383, GameFamily.UltraSunUltraMoon, "en", SaveGame.UltraSun)!;
        var poipole = provider.GetLocations(803, GameFamily.UltraSunUltraMoon, "en")!;
        var hypno = provider.GetLocations(97, GameFamily.UltraSunUltraMoon, "en")!;
        var islandScan = Enumerable.Range(1, 807)
            .Where(species => provider.GetLocations(species, GameFamily.UltraSunUltraMoon, "en")!.Any(location => location.Method == EncounterMethod.IslandScan))
            .ToArray();

        // Assert
        Assert.Contains(nihilego, location => location.AreaName == "Ultra Deep Sea" && location.Method == EncounterMethod.UltraWormhole);
        Assert.Contains(groudonInUltraSun, location => location.AreaName == "Ultra Space Wilds" && location.Method == EncounterMethod.UltraWormhole);
        Assert.Contains(poipole, location => location.Method == EncounterMethod.Special);
        Assert.DoesNotContain(hypno, location => location.Method == EncounterMethod.IslandScan);
        Assert.Equal(28, islandScan.Length);
        Assert.Contains(4, islandScan);
    }

    /// <summary>
    /// Verifies that a species that can't be found has no locations, and one outside the game has none at all.
    /// </summary>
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
