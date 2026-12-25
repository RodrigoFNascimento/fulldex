using FullDex.Domain;
using PKHeX.Core;
using Xunit;

namespace FullDex.Infrastructure.Tests.Integration;

/// <summary>
/// Verifies the game family of each supported save.
/// </summary>
public sealed class GameFamilyMappingTests
{
    /// <summary>
    /// Verifies the game family of each supported save.
    /// </summary>
    [Fact]
    public void Each_supported_save_maps_to_its_game_family()
    {
        // Arrange
        var saves = new (SaveFile Save, GameFamily Expected)[]
        {
            (new SAV3FRLG(), GameFamily.FireRedLeafGreen),
            (new SAV3RS(), GameFamily.RubySapphireEmerald),
            (new SAV3E(), GameFamily.RubySapphireEmerald),
            (new SAV4DP(), GameFamily.DiamondPearl),
            (new SAV4Pt(), GameFamily.Platinum),
            (new SAV4HGSS(), GameFamily.HeartGoldSoulSilver),
            (new SAV5BW(), GameFamily.BlackWhite),
            (new SAV5B2W2(), GameFamily.Black2White2),
            (new SAV6XY(), GameFamily.XY),
            (new SAV6AO(), GameFamily.OmegaRubyAlphaSapphire),
            (new SAV7SM(), GameFamily.SunMoon),
            (new SAV7USUM(), GameFamily.UltraSunUltraMoon)
        };

        // Act
        var mapped = saves.Select(item => PkhexSaveFileParser.GetFamily(item.Save)).ToArray();

        // Assert
        Assert.Equal(saves.Select(item => (GameFamily?)item.Expected), mapped);
    }

    /// <summary>
    /// Verifies that Emerald, HeartGold, SoulSilver, and the Generation V to VII games are told apart from the other
    /// games of their family, and that the other paired games aren't.
    /// </summary>
    [Fact]
    public void Single_game_is_known_only_when_the_save_records_it()
    {
        // Arrange
        var saves = new (SaveFile Save, SaveGame? Expected)[]
        {
            (new SAV3FRLG(), null),
            (new SAV3RS(), null),
            (new SAV3E(), SaveGame.Emerald),
            (new SAV4DP(), null),
            (new SAV4HGSS { Version = GameVersion.HG }, SaveGame.HeartGold),
            (new SAV4HGSS { Version = GameVersion.SS }, SaveGame.SoulSilver),
            (new SAV5BW { Version = GameVersion.B }, SaveGame.Black),
            (new SAV5BW { Version = GameVersion.W }, SaveGame.White),
            (new SAV5B2W2 { Version = GameVersion.B2 }, SaveGame.Black2),
            (new SAV5B2W2 { Version = GameVersion.W2 }, SaveGame.White2),
            (new SAV6XY { Version = GameVersion.X }, SaveGame.X),
            (new SAV6XY { Version = GameVersion.Y }, SaveGame.Y),
            (new SAV6AO { Version = GameVersion.OR }, SaveGame.OmegaRuby),
            (new SAV6AO { Version = GameVersion.AS }, SaveGame.AlphaSapphire),
            (new SAV7SM { Version = GameVersion.SN }, SaveGame.Sun),
            (new SAV7SM { Version = GameVersion.MN }, SaveGame.Moon),
            (new SAV7USUM { Version = GameVersion.US }, SaveGame.UltraSun),
            (new SAV7USUM { Version = GameVersion.UM }, SaveGame.UltraMoon)
        };

        // Act
        var games = saves.Select(item => PkhexSaveFileParser.GetGame(item.Save)).ToArray();

        // Assert
        Assert.Equal(saves.Select(item => item.Expected), games);
    }
}
