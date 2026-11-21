using FullDex.Domain;
using FullDex.Infrastructure.Tests.Fixtures;
using PKHeX.Core;
using Xunit;

namespace FullDex.Infrastructure.Tests;

/// <summary>
/// Verifies PKHeX-backed save-file detection boundaries.
/// </summary>
public sealed class PkhexSaveFileParserTests
{
    /// <summary>Verifies that a Black 2 or White 2 save reports the game recorded in its data.</summary>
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
        Assert.Equal(RegionalPokedex.UpdatedUnova, result.RegionalPokedex);
        Assert.Equal(expected, result.Game);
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
}