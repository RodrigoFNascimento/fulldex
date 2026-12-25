using FullDex.Application;
using FullDex.Domain;
using Xunit;

namespace FullDex.Infrastructure.Tests.Integration;

/// <summary>
/// Tests the learnsets built from the PKHeX.Core learn sources.
/// </summary>
public sealed class PkhexLearnsetTests
{
    /// <summary>
    /// Verifies that level-up moves come from the save's game, in learn order, with levels and types.
    /// </summary>
    [Fact]
    public void Level_up_moves_follow_the_game()
    {
        // Arrange
        var provider = new PkhexSpeciesGameDataProvider();

        // Act
        var heartGold = provider.GetLearnset(25, GameFamily.HeartGoldSoulSilver, "en");
        var black2 = provider.GetLearnset(25, GameFamily.Black2White2, "en");

        // Assert
        Assert.Equal(new LearnableMove(84, "Thunder Shock", PokemonType.Electric, Level: 1), heartGold!.LevelUp![0]);
        Assert.Contains(new LearnableMove(486, "Electro Ball", PokemonType.Electric, Level: 18), black2!.LevelUp!);
        Assert.DoesNotContain(heartGold.LevelUp, move => move.MoveId == 486);
    }

    /// <summary>
    /// Verifies that machine moves are labeled with the generation's TM and HM numbers, TMs first.
    /// </summary>
    [Theory]
    [InlineData(GameFamily.RubySapphireEmerald)]
    [InlineData(GameFamily.DiamondPearl)]
    [InlineData(GameFamily.BlackWhite)]
    [InlineData(GameFamily.XY)]
    [InlineData(GameFamily.OmegaRubyAlphaSapphire)]
    public void Machines_use_tm_and_hm_numbers(GameFamily game)
    {
        // Arrange
        var provider = new PkhexSpeciesGameDataProvider();

        // Act
        var machines = provider.GetLearnset(25, game, "en")!.Machines!;

        // Assert
        Assert.Contains(machines, move => move.Name == "Thunderbolt" && move.Machine == "TM24");
        Assert.Contains(machines, move => move.Name == "Strength" && move.Machine == "HM04");
        Assert.True(machines.TakeWhile(move => move.Machine!.StartsWith("TM", StringComparison.Ordinal)).Count()
            == machines.Count(move => move.Machine!.StartsWith("TM", StringComparison.Ordinal)));
    }

    /// <summary>
    /// Verifies that FireRed and LeafGreen list their own tutor moves, including the ultimate move.
    /// </summary>
    [Fact]
    public void FireRed_and_LeafGreen_tutors_include_their_own_moves()
    {
        // Arrange
        var provider = new PkhexSpeciesGameDataProvider();

        // Act
        var tutors = provider.GetLearnset(6, GameFamily.FireRedLeafGreen, "en")!.Tutor!.Select(move => move.Name).ToArray();

        // Assert
        Assert.Contains("Blast Burn", tutors);
        Assert.Contains("Mega Punch", tutors);
        Assert.DoesNotContain("Fire Punch", tutors);
    }

    /// <summary>
    /// Verifies that tutor moves are left out where the games of the family disagree, as Ruby and Sapphire have no
    /// tutors.
    /// </summary>
    [Fact]
    public void Tutors_are_left_out_when_games_disagree()
    {
        // Arrange
        var provider = new PkhexSpeciesGameDataProvider();

        // Act
        var learnset = provider.GetLearnset(6, GameFamily.RubySapphireEmerald, "en");

        // Assert
        Assert.Null(learnset!.Tutor);
        Assert.NotNull(learnset.LevelUp);
    }

    /// <summary>
    /// Verifies that egg moves are listed and move names use the requested language.
    /// </summary>
    [Fact]
    public void Egg_moves_use_the_requested_language()
    {
        // Arrange
        var provider = new PkhexSpeciesGameDataProvider();

        // Act
        var egg = provider.GetLearnset(4, GameFamily.Platinum, "es")!.Egg!;

        // Assert
        Assert.Contains(egg, move => move.MoveId == 200 && move.Name == "Enfado");
    }

    /// <summary>
    /// Verifies that every species of every supported game has a learnset, an evolution family, and locations.
    /// </summary>
    [Fact]
    public void Every_species_of_every_game_has_reference_data()
    {
        // Arrange
        var provider = new PkhexSpeciesGameDataProvider();
        var games = Enum.GetValues<GameFamily>();

        // Act
        var missing = games
            .SelectMany(game => Enumerable.Range(1, GetSpeciesCount(game))
                .Where(species => provider.GetLearnset(species, game, "en") is null
                    || provider.GetEvolutionChain(species, game, "en") is null
                    || provider.GetLocations(species, game, "en") is null)
                .Select(species => (game, species)))
            .ToArray();

        // Assert
        Assert.Empty(missing);
    }

    /// <summary>
    /// Verifies that X and Y list their type tutors and give Fairy moves the Fairy type.
    /// </summary>
    [Fact]
    public void X_and_y_learnsets_have_type_tutors_and_fairy_moves()
    {
        // Arrange
        var provider = new PkhexSpeciesGameDataProvider();

        // Act
        var charizard = provider.GetLearnset(6, GameFamily.XY, "en")!;
        var clefairy = provider.GetLearnset(35, GameFamily.XY, "en")!;

        // Assert
        Assert.Contains(charizard.Tutor!, move => move.Name == "Fire Pledge");
        Assert.Contains(charizard.Tutor!, move => move.Name == "Blast Burn");
        Assert.Contains(clefairy.LevelUp!, move => move.Name == "Moonblast" && move.Type == PokemonType.Fairy);
        Assert.Contains(clefairy.Machines!, move => move.Name == "Dazzling Gleam" && move.Machine == "TM99");
    }

    /// <summary>
    /// Verifies that Omega Ruby and Alpha Sapphire number their seven HMs and list their expanded tutors.
    /// </summary>
    [Fact]
    public void Omega_ruby_and_alpha_sapphire_have_seven_hms_and_more_tutors()
    {
        // Arrange
        var provider = new PkhexSpeciesGameDataProvider();

        // Act
        var learnset = provider.GetLearnset(130, GameFamily.OmegaRubyAlphaSapphire, "en")!;
        var xy = provider.GetLearnset(130, GameFamily.XY, "en")!;

        // Assert
        Assert.Contains(learnset.Machines!, move => move.Name == "Dive" && move.Machine == "HM07");
        Assert.Contains(learnset.Tutor!, move => move.Name == "Iron Tail");
        Assert.DoesNotContain(xy.Tutor ?? [], move => move.Name == "Iron Tail");
    }

    /// <summary>
    /// Verifies that Sun and Moon number their TMs without HMs, and that an Alolan form learns its own moves.
    /// </summary>
    [Fact]
    public void Sun_and_moon_have_no_hms_and_alolan_moves()
    {
        // Arrange
        var provider = new PkhexSpeciesGameDataProvider();

        // Act
        var pikachu = provider.GetLearnset(25, GameFamily.SunMoon, "en")!;
        var vulpix = provider.GetLearnset(37, GameFamily.SunMoon, "en")!;

        // Assert
        Assert.Contains(pikachu.Machines!, move => move.Name == "Thunderbolt" && move.Machine == "TM24");
        Assert.All(pikachu.Machines!, move => Assert.StartsWith("TM", move.Machine, StringComparison.Ordinal));
        Assert.Contains(vulpix.LevelUp!, move => move.Name == "Powder Snow" && move.Type == PokemonType.Ice);
        Assert.DoesNotContain(vulpix.LevelUp!, move => move.Name == "Ember");
    }

    /// <summary>
    /// Verifies that Ultra Sun and Ultra Moon list the Battle Point tutors that Sun and Moon don't have.
    /// </summary>
    [Fact]
    public void Ultra_sun_and_ultra_moon_have_the_expanded_tutors()
    {
        // Arrange
        var provider = new PkhexSpeciesGameDataProvider();

        // Act
        var ultra = provider.GetLearnset(6, GameFamily.UltraSunUltraMoon, "en")!;
        var sunMoon = provider.GetLearnset(6, GameFamily.SunMoon, "en")!;

        // Assert
        Assert.Contains(ultra.Tutor!, move => move.Name == "Dragon Pulse");
        Assert.Contains(ultra.Tutor!, move => move.Name == "Blast Burn");
        Assert.DoesNotContain(sunMoon.Tutor!, move => move.Name == "Dragon Pulse");
    }

    /// <summary>
    /// Verifies that a species outside the game has no learnset.
    /// </summary>
    [Fact]
    public void Species_outside_the_game_has_no_learnset()
    {
        // Arrange
        var provider = new PkhexSpeciesGameDataProvider();

        // Act
        var learnset = provider.GetLearnset(494, GameFamily.Platinum, "en");

        // Assert
        Assert.Null(learnset);
    }

    private static int GetSpeciesCount(GameFamily game) => game switch
    {
        GameFamily.RedBlue or GameFamily.Yellow => 151,
        GameFamily.GoldSilver or GameFamily.Crystal => 251,
        GameFamily.FireRedLeafGreen or GameFamily.RubySapphireEmerald => 386,
        GameFamily.DiamondPearl or GameFamily.Platinum or GameFamily.HeartGoldSoulSilver => 493,
        GameFamily.BlackWhite or GameFamily.Black2White2 => 649,
        GameFamily.XY or GameFamily.OmegaRubyAlphaSapphire => 721,
        GameFamily.SunMoon => 802,
        _ => 807
    };
}
