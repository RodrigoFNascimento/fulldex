using FullDex.Infrastructure.Tests.Fixtures;
using Xunit;

namespace FullDex.Infrastructure.Tests;

/// <summary>
/// Verifies PKHeX-backed save-file detection boundaries.
/// </summary>
public sealed class PkhexSaveFileParserTests
{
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