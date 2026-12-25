using FullDex.Domain;
using FullDex.Infrastructure.Tests.Integration.Fixtures;
using PKHeX.Core;
using Xunit;

namespace FullDex.Infrastructure.Tests.Integration;

/// <summary>
/// Verifies PKHeX-backed save-file detection boundaries.
/// </summary>
public sealed class PkhexSaveFileParserTests
{
    /// <summary>
    /// Verifies that a Red, Blue, or Yellow save is read as a Game Boy save of its family, with its Pokédex progress.
    /// </summary>
    /// <param name="isYellow">Whether the synthetic save is a Yellow save.</param>
    /// <param name="expected">The game family the parser should report.</param>
    [Theory]
    [InlineData(false, GameFamily.RedBlue)]
    [InlineData(true, GameFamily.Yellow)]
    public async Task Reads_a_red_blue_or_yellow_save(bool isYellow, GameFamily expected)
    {
        // Arrange
        var parser = new PkhexSaveFileParser();
        var save = SyntheticGameBoySaves.Create(isYellow);
        save.SetSeen((ushort)Species.Pikachu, true);
        save.SetCaught((ushort)Species.Pikachu, true);
        save.SetSeen((ushort)Species.Mew, true);
        await using var saveFile = new MemoryStream(SyntheticGameBoySaves.Write(save));

        // Act
        var result = await parser.ParseAsync(saveFile, TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(SaveFileKind.GameBoy, result.Kind);
        Assert.Equal(expected, result.Family);
        Assert.Null(result.Game);
        Assert.Equal(151, result.Progress.TotalSpecies);
        Assert.Equal([(int)Species.Pikachu, (int)Species.Mew], result.Progress.SeenSpecies.Order());
        Assert.Equal([(int)Species.Pikachu], result.Progress.CaughtSpecies);
    }

    /// <summary>
    /// Verifies that a Game Boy save with an emulator's footer after the save data is read.
    /// </summary>
    /// <param name="footerLength">The length of the footer.</param>
    [Theory]
    [InlineData(0x10)]
    [InlineData(0x2C)]
    [InlineData(0x30)]
    public async Task Reads_a_red_or_blue_save_with_an_emulator_footer(int footerLength)
    {
        // Arrange
        var parser = new PkhexSaveFileParser();
        var bytes = SyntheticGameBoySaves.Write(SyntheticGameBoySaves.Create(isYellow: false));
        await using var saveFile = new MemoryStream([.. bytes, .. new byte[footerLength]]);

        // Act
        var result = await parser.ParseAsync(saveFile, TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(GameFamily.RedBlue, result.Family);
    }

    /// <summary>
    /// Verifies that a Red, Blue, or Yellow save whose checksum doesn't match is rejected as malformed.
    /// </summary>
    [Fact]
    public async Task Rejects_a_red_or_blue_save_with_an_invalid_checksum()
    {
        // Arrange
        var parser = new PkhexSaveFileParser();
        var bytes = SyntheticGameBoySaves.Write(SyntheticGameBoySaves.Create(isYellow: false));
        bytes[0x2600] ^= 0xFF;
        await using var saveFile = new MemoryStream(bytes);

        // Act
        var exception = await Record.ExceptionAsync(() => parser.ParseAsync(saveFile, TestContext.Current.CancellationToken).AsTask());

        // Assert
        Assert.IsType<InvalidDataException>(exception);
    }

    /// <summary>
    /// Verifies that a Game Boy sized payload that isn't a save is rejected as unsupported.
    /// </summary>
    [Fact]
    public async Task Rejects_an_unidentified_game_boy_payload()
    {
        // Arrange
        var parser = new PkhexSaveFileParser();
        await using var saveFile = new MemoryStream(new byte[0x8000]);

        // Act
        var exception = await Record.ExceptionAsync(() => parser.ParseAsync(saveFile, TestContext.Current.CancellationToken).AsTask());

        // Assert
        Assert.IsType<NotSupportedException>(exception);
    }

    /// <summary>
    /// Verifies that a file larger than any save, such as a game, is rejected without reading it into memory.
    /// </summary>
    [Fact]
    public async Task Rejects_a_file_larger_than_any_save_without_reading_it()
    {
        // Arrange
        var parser = new PkhexSaveFileParser();
        await using var game = new MemoryStream(new byte[0x8007B]);

        // Act
        var exception = await Record.ExceptionAsync(() => parser.ParseAsync(game, TestContext.Current.CancellationToken).AsTask());

        // Assert
        Assert.IsType<NotSupportedException>(exception);
        Assert.Equal(0, game.Position);
    }

    /// <summary>
    /// Verifies that a Game Boy save one byte too long or too short is rejected before detection.
    /// </summary>
    /// <param name="lengthChange">The number of bytes added to or removed from the save.</param>
    [Theory]
    [InlineData(-1)]
    [InlineData(1)]
    public async Task Rejects_a_game_boy_save_of_the_wrong_size(int lengthChange)
    {
        // Arrange
        var parser = new PkhexSaveFileParser();
        var bytes = SyntheticGameBoySaves.Write(SyntheticGameBoySaves.Create(isYellow: false));
        await using var saveFile = new MemoryStream(new byte[bytes.Length + lengthChange]);
        saveFile.Write(bytes, 0, Math.Min(bytes.Length, bytes.Length + lengthChange));
        saveFile.Position = 0;

        // Act
        var exception = await Record.ExceptionAsync(() => parser.ParseAsync(saveFile, TestContext.Current.CancellationToken).AsTask());

        // Assert
        Assert.IsType<NotSupportedException>(exception);
    }

    /// <summary>
    /// Verifies that a Gold, Silver, or Crystal save is read as a Game Boy Color save of its family.
    /// </summary>
    /// <param name="isCrystal">Whether the synthetic save is a Crystal save.</param>
    /// <param name="expected">The game family the parser should report.</param>
    [Theory]
    [InlineData(false, GameFamily.GoldSilver)]
    [InlineData(true, GameFamily.Crystal)]
    public async Task Reads_a_gold_silver_or_crystal_save(bool isCrystal, GameFamily expected)
    {
        // Arrange
        var parser = new PkhexSaveFileParser();
        var save = SyntheticGameBoySaves.CreateGameBoyColor(isCrystal);
        save.SetSeen((ushort)Species.Chikorita, true);
        save.SetCaught((ushort)Species.Chikorita, true);
        save.SetSeen((ushort)Species.Celebi, true);
        await using var saveFile = new MemoryStream(SyntheticGameBoySaves.Write(save));

        // Act
        var result = await parser.ParseAsync(saveFile, TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(SaveFileKind.GameBoyColor, result.Kind);
        Assert.Equal(expected, result.Family);
        Assert.Null(result.Game);
        Assert.Equal(251, result.Progress.TotalSpecies);
        Assert.Equal([(int)Species.Chikorita, (int)Species.Celebi], result.Progress.SeenSpecies.Order());
        Assert.Equal([(int)Species.Chikorita], result.Progress.CaughtSpecies);
    }

    /// <summary>
    /// Verifies that a Gold, Silver, or Crystal save with an emulator's real-time clock footer is read.
    /// </summary>
    /// <param name="footerLength">The length of the footer.</param>
    [Theory]
    [InlineData(0x10)]
    [InlineData(0x2C)]
    [InlineData(0x30)]
    public async Task Reads_a_crystal_save_with_an_emulator_footer(int footerLength)
    {
        // Arrange
        var parser = new PkhexSaveFileParser();
        var bytes = SyntheticGameBoySaves.Write(SyntheticGameBoySaves.CreateGameBoyColor(isCrystal: true));
        await using var saveFile = new MemoryStream([.. bytes, .. new byte[footerLength]]);

        // Act
        var result = await parser.ParseAsync(saveFile, TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(GameFamily.Crystal, result.Family);
    }

    /// <summary>
    /// Verifies that a Gold, Silver, or Crystal save whose checksum doesn't match is rejected as malformed.
    /// </summary>
    [Fact]
    public async Task Rejects_a_gold_or_silver_save_with_an_invalid_checksum()
    {
        // Arrange
        var parser = new PkhexSaveFileParser();
        var bytes = SyntheticGameBoySaves.Write(SyntheticGameBoySaves.CreateGameBoyColor(isCrystal: false));
        bytes[0x2100] ^= 0xFF;
        await using var saveFile = new MemoryStream(bytes);

        // Act
        var exception = await Record.ExceptionAsync(() => parser.ParseAsync(saveFile, TestContext.Current.CancellationToken).AsTask());

        // Assert
        Assert.IsType<InvalidDataException>(exception);
    }

    /// <summary>
    /// Verifies that a Japanese-sized Game Boy Color payload that isn't a save is rejected as unsupported.
    /// </summary>
    [Fact]
    public async Task Rejects_an_unidentified_japanese_game_boy_color_payload()
    {
        // Arrange
        var parser = new PkhexSaveFileParser();
        await using var saveFile = new MemoryStream(new byte[0x10000]);

        // Act
        var exception = await Record.ExceptionAsync(() => parser.ParseAsync(saveFile, TestContext.Current.CancellationToken).AsTask());

        // Assert
        Assert.IsType<NotSupportedException>(exception);
    }

    /// <summary>
    /// Verifies that a HeartGold or SoulSilver save reports the game recorded in its data, and that a save whose
    /// recorded value is neither game is still read, without a game.
    /// </summary>
    /// <param name="version">The game written into the synthetic save.</param>
    /// <param name="expected">The game the parser should report.</param>
    [Theory]
    [InlineData(GameVersion.HG, SaveGame.HeartGold)]
    [InlineData(GameVersion.SS, SaveGame.SoulSilver)]
    [InlineData(GameVersion.Any, null)]
    [InlineData(GameVersion.Pt, null)]
    public async Task Reports_the_game_recorded_in_a_heartgold_or_soulsilver_save(GameVersion version, SaveGame? expected)
    {
        // Arrange
        var parser = new PkhexSaveFileParser();
        await using var saveFile = new MemoryStream(SyntheticHeartGoldSoulSilverSaves.Create(version));

        // Act
        var result = await parser.ParseAsync(saveFile, TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(GameFamily.HeartGoldSoulSilver, result.Family);
        Assert.Equal(expected, result.Game);
    }

    /// <summary>
    /// Verifies that a Black 2 or White 2 save reports the game recorded in its data.
    /// </summary>
    /// <param name="version">The game written into the synthetic save.</param>
    /// <param name="expected">The game the parser should report.</param>
    [Theory]
    [InlineData(GameVersion.B2, SaveGame.Black2)]
    [InlineData(GameVersion.W2, SaveGame.White2)]
    public async Task Reports_the_game_recorded_in_a_black_2_or_white_2_save(GameVersion version, SaveGame expected)
    {
        // Arrange
        var parser = new PkhexSaveFileParser();
        var save = new SAV5B2W2 { Version = version };
        await using var saveFile = new MemoryStream(save.Write().ToArray());

        // Act
        var result = await parser.ParseAsync(saveFile, TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(GameFamily.Black2White2, result.Family);
        Assert.Equal(expected, result.Game);
    }

    /// <summary>
    /// Verifies that a save reports its trainer, so the same save is recognized between launches.
    /// </summary>
    [Fact]
    public async Task Reports_the_trainer_that_identifies_the_save()
    {
        // Arrange
        var parser = new PkhexSaveFileParser();
        var save = new SAV5B2W2 { Version = GameVersion.B2, OT = "Rosa", TID16 = 12345, SID16 = 54321 };
        await using var saveFile = new MemoryStream(save.Write().ToArray());

        // Act
        var result = await parser.ParseAsync(saveFile, TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(
            new FullDex.Application.SaveIdentity(SaveFileKind.NintendoDs, GameFamily.Black2White2, "Rosa", (54321u << 16) | 12345u),
            result.Identity);
    }

    /// <summary>
    /// Verifies that a blank save with no trainer name or ID has no identity, so blank saves aren't confused.
    /// </summary>
    [Fact]
    public void Blank_trainer_has_no_identity()
    {
        // Arrange
        var save = new SAV5B2W2 { OT = string.Empty, ID32 = 0 };

        // Act
        var identity = PkhexSaveFileParser.GetIdentity(SaveFileKind.NintendoDs, GameFamily.Black2White2, save);

        // Assert
        Assert.Null(identity);
    }

    /// <summary>
    /// Verifies that an X or Y save is read as a Nintendo 3DS save of its game, with its Pokédex progress.
    /// </summary>
    /// <param name="version">The game written into the synthetic save.</param>
    /// <param name="expected">The game the parser should report.</param>
    [Theory]
    [InlineData(GameVersion.X, SaveGame.X)]
    [InlineData(GameVersion.Y, SaveGame.Y)]
    public async Task Reads_an_x_or_y_save(GameVersion version, SaveGame expected)
    {
        // Arrange
        var parser = new PkhexSaveFileParser();
        var save = new SAV6XY { Version = version };
        save.SetSeen((ushort)Species.Pikachu, true);
        save.SetCaught((ushort)Species.Pikachu, true);
        save.SetSeen((ushort)Species.Xerneas, true);
        await using var saveFile = new MemoryStream(Synthetic3dsSaves.Write(save));

        // Act
        var result = await parser.ParseAsync(saveFile, TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(SaveFileKind.Nintendo3ds, result.Kind);
        Assert.Equal(GameFamily.XY, result.Family);
        Assert.Equal(expected, result.Game);
        Assert.Equal(721, result.Progress.TotalSpecies);
        Assert.Equal([(int)Species.Pikachu, (int)Species.Xerneas], result.Progress.SeenSpecies.Order());
        Assert.Equal([(int)Species.Pikachu], result.Progress.CaughtSpecies);
    }

    /// <summary>
    /// Verifies that an Omega Ruby or Alpha Sapphire save is read as a Nintendo 3DS save of its game.
    /// </summary>
    /// <param name="version">The game written into the synthetic save.</param>
    /// <param name="expected">The game the parser should report.</param>
    [Theory]
    [InlineData(GameVersion.OR, SaveGame.OmegaRuby)]
    [InlineData(GameVersion.AS, SaveGame.AlphaSapphire)]
    public async Task Reads_an_omega_ruby_or_alpha_sapphire_save(GameVersion version, SaveGame expected)
    {
        // Arrange
        var parser = new PkhexSaveFileParser();
        var save = new SAV6AO { Version = version };
        save.SetSeen((ushort)Species.Groudon, true);
        save.SetCaught((ushort)Species.Groudon, true);
        save.SetSeen((ushort)Species.Kyogre, true);
        await using var saveFile = new MemoryStream(Synthetic3dsSaves.Write(save));

        // Act
        var result = await parser.ParseAsync(saveFile, TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(SaveFileKind.Nintendo3ds, result.Kind);
        Assert.Equal(GameFamily.OmegaRubyAlphaSapphire, result.Family);
        Assert.Equal(expected, result.Game);
        Assert.Equal(721, result.Progress.TotalSpecies);
        Assert.Equal([(int)Species.Kyogre, (int)Species.Groudon], result.Progress.SeenSpecies.Order());
        Assert.Equal([(int)Species.Groudon], result.Progress.CaughtSpecies);
    }

    /// <summary>
    /// Verifies that an Omega Ruby or Alpha Sapphire save whose block checksum doesn't match is rejected as malformed.
    /// </summary>
    [Fact]
    public async Task Rejects_an_omega_ruby_or_alpha_sapphire_save_with_an_invalid_checksum()
    {
        // Arrange
        var parser = new PkhexSaveFileParser();
        var bytes = Synthetic3dsSaves.Write(new SAV6AO { Version = GameVersion.OR });
        bytes[0x100] ^= 0xFF;
        await using var saveFile = new MemoryStream(bytes);

        // Act
        var exception = await Record.ExceptionAsync(() => parser.ParseAsync(saveFile, TestContext.Current.CancellationToken).AsTask());

        // Assert
        Assert.IsType<InvalidDataException>(exception);
    }

    /// <summary>
    /// Verifies that the Omega Ruby and Alpha Sapphire Special Demo is rejected as unsupported.
    /// </summary>
    [Fact]
    public async Task Rejects_the_omega_ruby_and_alpha_sapphire_special_demo()
    {
        // Arrange
        var parser = new PkhexSaveFileParser();
        await using var saveFile = new MemoryStream(new SAV6AODemo().Write().ToArray());

        // Act
        var exception = await Record.ExceptionAsync(() => parser.ParseAsync(saveFile, TestContext.Current.CancellationToken).AsTask());

        // Assert
        Assert.IsType<NotSupportedException>(exception);
    }

    /// <summary>
    /// Verifies that a Sun or Moon save is read as a Nintendo 3DS save of its game, with its Pokédex progress.
    /// </summary>
    /// <param name="version">The game written into the synthetic save.</param>
    /// <param name="expected">The game the parser should report.</param>
    [Theory]
    [InlineData(GameVersion.SN, SaveGame.Sun)]
    [InlineData(GameVersion.MN, SaveGame.Moon)]
    public async Task Reads_a_sun_or_moon_save(GameVersion version, SaveGame expected)
    {
        // Arrange
        var parser = new PkhexSaveFileParser();
        var save = new SAV7SM { Version = version };
        save.Zukan.SetSeen((ushort)Species.Rowlet, true);
        save.Zukan.SetCaught((ushort)Species.Rowlet, true);
        save.Zukan.SetSeen((ushort)Species.Necrozma, true);
        await using var saveFile = new MemoryStream(Synthetic3dsSaves.Write(save));

        // Act
        var result = await parser.ParseAsync(saveFile, TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(SaveFileKind.Nintendo3ds, result.Kind);
        Assert.Equal(GameFamily.SunMoon, result.Family);
        Assert.Equal(expected, result.Game);
        Assert.Equal(802, result.Progress.TotalSpecies);
        Assert.Equal([(int)Species.Rowlet, (int)Species.Necrozma], result.Progress.SeenSpecies.Order());
        Assert.Equal([(int)Species.Rowlet], result.Progress.CaughtSpecies);
    }

    /// <summary>
    /// Verifies that an Ultra Sun or Ultra Moon save is read as a Nintendo 3DS save of its game.
    /// </summary>
    /// <param name="version">The game written into the synthetic save.</param>
    /// <param name="expected">The game the parser should report.</param>
    [Theory]
    [InlineData(GameVersion.US, SaveGame.UltraSun)]
    [InlineData(GameVersion.UM, SaveGame.UltraMoon)]
    public async Task Reads_an_ultra_sun_or_ultra_moon_save(GameVersion version, SaveGame expected)
    {
        // Arrange
        var parser = new PkhexSaveFileParser();
        var save = new SAV7USUM { Version = version };
        save.Zukan.SetSeen((ushort)Species.Poipole, true);
        save.Zukan.SetCaught((ushort)Species.Poipole, true);
        save.Zukan.SetSeen((ushort)Species.Zeraora, true);
        await using var saveFile = new MemoryStream(Synthetic3dsSaves.Write(save));

        // Act
        var result = await parser.ParseAsync(saveFile, TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(SaveFileKind.Nintendo3ds, result.Kind);
        Assert.Equal(GameFamily.UltraSunUltraMoon, result.Family);
        Assert.Equal(expected, result.Game);
        Assert.Equal(807, result.Progress.TotalSpecies);
        Assert.Equal([(int)Species.Poipole, (int)Species.Zeraora], result.Progress.SeenSpecies.Order());
        Assert.Equal([(int)Species.Poipole], result.Progress.CaughtSpecies);
    }

    /// <summary>
    /// Verifies that an Ultra Sun or Ultra Moon save whose block checksum doesn't match is rejected as malformed.
    /// </summary>
    [Fact]
    public async Task Rejects_an_ultra_sun_or_ultra_moon_save_with_an_invalid_checksum()
    {
        // Arrange
        var parser = new PkhexSaveFileParser();
        var bytes = Synthetic3dsSaves.Write(new SAV7USUM { Version = GameVersion.US });
        bytes[0x100] ^= 0xFF;
        await using var saveFile = new MemoryStream(bytes);

        // Act
        var exception = await Record.ExceptionAsync(() => parser.ParseAsync(saveFile, TestContext.Current.CancellationToken).AsTask());

        // Assert
        Assert.IsType<InvalidDataException>(exception);
    }

    /// <summary>
    /// Verifies that a Sun or Moon save whose block checksum doesn't match is rejected as malformed.
    /// </summary>
    [Fact]
    public async Task Rejects_a_sun_or_moon_save_with_an_invalid_checksum()
    {
        // Arrange
        var parser = new PkhexSaveFileParser();
        var bytes = Synthetic3dsSaves.Write(new SAV7SM { Version = GameVersion.SN });
        bytes[0x100] ^= 0xFF;
        await using var saveFile = new MemoryStream(bytes);

        // Act
        var exception = await Record.ExceptionAsync(() => parser.ParseAsync(saveFile, TestContext.Current.CancellationToken).AsTask());

        // Assert
        Assert.IsType<InvalidDataException>(exception);
    }

    /// <summary>
    /// Verifies that an X or Y save whose block checksum doesn't match is rejected as malformed.
    /// </summary>
    [Fact]
    public async Task Rejects_an_x_or_y_save_with_an_invalid_checksum()
    {
        // Arrange
        var parser = new PkhexSaveFileParser();
        var bytes = Synthetic3dsSaves.Write(new SAV6XY { Version = GameVersion.X });
        bytes[0x100] ^= 0xFF;
        await using var saveFile = new MemoryStream(bytes);

        // Act
        var exception = await Record.ExceptionAsync(() => parser.ParseAsync(saveFile, TestContext.Current.CancellationToken).AsTask());

        // Assert
        Assert.IsType<InvalidDataException>(exception);
    }

    /// <summary>
    /// Verifies that a payload of the X and Y size without a block table is rejected as unsupported.
    /// </summary>
    [Fact]
    public async Task Rejects_an_unidentified_x_or_y_sized_payload()
    {
        // Arrange
        var parser = new PkhexSaveFileParser();
        await using var saveFile = new MemoryStream(new byte[SyntheticSaveFixtures.XYContainerLength]);

        // Act
        var exception = await Record.ExceptionAsync(() => parser.ParseAsync(saveFile, TestContext.Current.CancellationToken).AsTask());

        // Assert
        Assert.IsType<NotSupportedException>(exception);
    }

    /// <summary>
    /// Verifies that an X or Y save with a byte added or removed is rejected before detection.
    /// </summary>
    /// <param name="lengthChange">The number of bytes added to the save, or removed when negative.</param>
    [Theory]
    [InlineData(-1)]
    [InlineData(1)]
    public async Task Rejects_an_x_or_y_save_of_the_wrong_size(int lengthChange)
    {
        // Arrange
        var parser = new PkhexSaveFileParser();
        var bytes = Synthetic3dsSaves.Write(new SAV6XY { Version = GameVersion.X });
        Array.Resize(ref bytes, bytes.Length + lengthChange);
        await using var saveFile = new MemoryStream(bytes);

        // Act
        var exception = await Record.ExceptionAsync(() => parser.ParseAsync(saveFile, TestContext.Current.CancellationToken).AsTask());

        // Assert
        Assert.IsType<NotSupportedException>(exception);
    }

    /// <summary>
    /// Verifies that save data with an invalid Game Boy Advance container size is rejected.
    /// </summary>
    [Fact]
    public async Task Rejects_invalid_game_boy_advance_container_size()
    {
        // Arrange
        var parser = new PkhexSaveFileParser();
        await using var saveFile = new MemoryStream(new byte[SyntheticSaveFixtures.GbaContainerLength - 1]);

        // Act
        var exception = await Record.ExceptionAsync(() => parser.ParseAsync(saveFile, TestContext.Current.CancellationToken).AsTask());

        // Assert
        Assert.IsType<NotSupportedException>(exception);
    }

    /// <summary>
    /// Verifies that a correctly sized but unidentified Game Boy Advance payload is rejected.
    /// </summary>
    [Fact]
    public async Task Rejects_unidentified_game_boy_advance_payload()
    {
        // Arrange
        var parser = new PkhexSaveFileParser();
        await using var saveFile = new MemoryStream(new byte[SyntheticSaveFixtures.GbaContainerLength]);

        // Act
        var exception = await Record.ExceptionAsync(() => parser.ParseAsync(saveFile, TestContext.Current.CancellationToken).AsTask());

        // Assert
        Assert.IsType<NotSupportedException>(exception);
    }

    /// <summary>
    /// Verifies that save data with an invalid Nintendo DS container size is rejected.
    /// </summary>
    [Fact]
    public async Task Rejects_invalid_nintendo_ds_container_size()
    {
        // Arrange
        var parser = new PkhexSaveFileParser();
        await using var saveFile = new MemoryStream(new byte[SyntheticSaveFixtures.NintendoDsContainerLength - 1]);

        // Act
        var exception = await Record.ExceptionAsync(() => parser.ParseAsync(saveFile, TestContext.Current.CancellationToken).AsTask());

        // Assert
        Assert.IsType<NotSupportedException>(exception);
    }

    /// <summary>
    /// Verifies that a correctly sized but unidentified payload is rejected.
    /// </summary>
    [Fact]
    public async Task Rejects_unidentified_nintendo_ds_payload()
    {
        // Arrange
        var parser = new PkhexSaveFileParser();
        await using var saveFile = new MemoryStream(new byte[SyntheticSaveFixtures.NintendoDsContainerLength]);

        // Act
        var exception = await Record.ExceptionAsync(() => parser.ParseAsync(saveFile, TestContext.Current.CancellationToken).AsTask());

        // Assert
        Assert.IsType<NotSupportedException>(exception);
    }

    /// <summary>
    /// Verifies that a Game Boy Advance save with mGBA's real-time clock footer is read, with its Pokédex progress.
    /// </summary>
    [Fact]
    public async Task Reads_an_emerald_save_with_an_mgba_clock_footer()
    {
        // Arrange
        var parser = new PkhexSaveFileParser();
        await using var saveFile = new MemoryStream([.. CreateEmeraldSave(), .. MgbaClockFooter]);

        // Act
        var result = await parser.ParseAsync(saveFile, TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(SaveFileKind.GameBoyAdvance, result.Kind);
        Assert.Equal(SaveGame.Emerald, result.Game);
        Assert.Equal([(int)Species.Treecko], result.Progress.CaughtSpecies);
    }

    /// <summary>
    /// Verifies that the checksums are still checked when a Game Boy Advance save has a footer.
    /// </summary>
    [Fact]
    public async Task Rejects_an_emerald_save_with_an_mgba_clock_footer_and_an_invalid_checksum()
    {
        // Arrange
        var parser = new PkhexSaveFileParser();
        var bytes = CreateEmeraldSave();
        bytes[0x10] ^= 0xFF;
        await using var saveFile = new MemoryStream([.. bytes, .. MgbaClockFooter]);

        // Act
        var exception = await Record.ExceptionAsync(() => parser.ParseAsync(saveFile, TestContext.Current.CancellationToken).AsTask());

        // Assert
        Assert.IsType<InvalidDataException>(exception);
    }

    /// <summary>
    /// Verifies that a valid Game Boy Advance save followed by data of any other length is rejected.
    /// </summary>
    /// <param name="extraLength">The number of bytes after the save data.</param>
    [Theory]
    [InlineData(0x0F)]
    [InlineData(0x11)]
    [InlineData(0x2C)]
    [InlineData(0x7A)]
    public async Task Rejects_an_emerald_save_with_an_unknown_footer_length(int extraLength)
    {
        // Arrange
        var parser = new PkhexSaveFileParser();
        await using var saveFile = new MemoryStream([.. CreateEmeraldSave(), .. new byte[extraLength]]);

        // Act
        var exception = await Record.ExceptionAsync(() => parser.ParseAsync(saveFile, TestContext.Current.CancellationToken).AsTask());

        // Assert
        Assert.IsType<NotSupportedException>(exception);
    }

    /// <summary>
    /// Verifies that a Generation IV save in a DeSmuME .dsv file is read.
    /// </summary>
    [Fact]
    public async Task Reads_a_heartgold_save_with_a_desmume_footer()
    {
        // Arrange
        var parser = new PkhexSaveFileParser();
        var bytes = SyntheticHeartGoldSoulSilverSaves.Create(GameVersion.HG);
        await using var saveFile = new MemoryStream([.. bytes, .. CreateDeSmuMEFooter()]);

        // Act
        var result = await parser.ParseAsync(saveFile, TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(SaveFileKind.NintendoDs, result.Kind);
        Assert.Equal(SaveGame.HeartGold, result.Game);
    }

    /// <summary>
    /// Verifies that a Generation V save in a DeSmuME .dsv file is read.
    /// </summary>
    [Fact]
    public async Task Reads_a_black_2_save_with_a_desmume_footer()
    {
        // Arrange
        var parser = new PkhexSaveFileParser();
        var bytes = new SAV5B2W2 { Version = GameVersion.B2 }.Write().ToArray();
        await using var saveFile = new MemoryStream([.. bytes, .. CreateDeSmuMEFooter()]);

        // Act
        var result = await parser.ParseAsync(saveFile, TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(SaveFileKind.NintendoDs, result.Kind);
        Assert.Equal(SaveGame.Black2, result.Game);
    }

    /// <summary>
    /// Verifies that data as long as DeSmuME's footer, but without its signature, isn't taken for the footer.
    /// </summary>
    [Fact]
    public async Task Rejects_a_black_2_save_when_the_desmume_footer_has_no_signature()
    {
        // Arrange
        var parser = new PkhexSaveFileParser();
        var bytes = new SAV5B2W2 { Version = GameVersion.B2 }.Write().ToArray();
        await using var saveFile = new MemoryStream([.. bytes, .. new byte[CreateDeSmuMEFooter().Length]]);

        // Act
        var exception = await Record.ExceptionAsync(() => parser.ParseAsync(saveFile, TestContext.Current.CancellationToken).AsTask());

        // Assert
        Assert.IsType<NotSupportedException>(exception);
    }

    /// <summary>
    /// Verifies that the checksums are still checked when a Nintendo DS save has a footer.
    /// </summary>
    [Fact]
    public async Task Rejects_a_black_2_save_with_a_desmume_footer_and_an_invalid_checksum()
    {
        // Arrange
        var parser = new PkhexSaveFileParser();
        var bytes = new SAV5B2W2 { Version = GameVersion.B2 }.Write().ToArray();
        bytes[0x10] ^= 0xFF;
        await using var saveFile = new MemoryStream([.. bytes, .. CreateDeSmuMEFooter()]);

        // Act
        var exception = await Record.ExceptionAsync(() => parser.ParseAsync(saveFile, TestContext.Current.CancellationToken).AsTask());

        // Assert
        Assert.IsType<InvalidDataException>(exception);
    }

    // The seven date and time bytes, the control byte, and the 64-bit time of the last clock read.
    private static byte[] MgbaClockFooter =>
        [0x26, 0x12, 0x23, 0x03, 0x10, 0x30, 0x00, 0x40, 0x00, 0xF1, 0x53, 0x65, 0x00, 0x00, 0x00, 0x00];

    private static byte[] CreateEmeraldSave()
    {
        var save = SyntheticEmeraldSaves.Create();
        save.SetSeen((ushort)Species.Treecko, true);
        save.SetCaught((ushort)Species.Treecko, true);
        return save.Write().ToArray();
    }

    // The note for people, six 32-bit numbers that describe the save memory, and the signature.
    private static byte[] CreateDeSmuMEFooter() =>
    [
        .. "|<--Snip above here to create a raw sav by excluding this DeSmuME savedata footer:"u8,
        .. new byte[6 * sizeof(uint)],
        .. "|-DESMUME SAVE-|"u8
    ];
}