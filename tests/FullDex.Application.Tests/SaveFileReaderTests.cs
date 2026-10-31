using FullDex.Domain;
using NSubstitute;
using Xunit;

namespace FullDex.Application.Tests;

/// <summary>
/// Tests save-file reading outcomes.
/// </summary>
public sealed class SaveFileReaderTests
{
    /// <summary>Verifies that unsupported files produce a user-facing message.</summary>
    [Fact]
    public async Task Returns_a_user_facing_message_for_unsupported_files()
    {
        // Arrange
        var parser = Substitute.For<ISaveFileParser>();
        parser.ParseAsync(Arg.Any<Stream>(), Arg.Any<CancellationToken>())
            .Returns<ValueTask<SaveFileReadResult>>(_ => throw new NotSupportedException());
        var reader = new SaveFileReader(parser);

        // Act
        var outcome = await reader.ReadAsync(new MemoryStream(), TestContext.Current.CancellationToken);

        // Assert
        Assert.False(outcome.Succeeded);
        Assert.Equal(SaveFileDiagnosticKind.UnsupportedFormat, outcome.DiagnosticKind);
        Assert.Equal("This save file format is not supported yet.", outcome.ErrorMessage);
    }

    /// <summary>Verifies that malformed files produce a typed user-facing diagnostic.</summary>
    [Fact]
    public async Task Returns_a_malformed_file_diagnostic_for_invalid_data()
    {
        // Arrange
        var parser = Substitute.For<ISaveFileParser>();
        parser.ParseAsync(Arg.Any<Stream>(), Arg.Any<CancellationToken>())
            .Returns<ValueTask<SaveFileReadResult>>(_ => throw new InvalidDataException());
        var reader = new SaveFileReader(parser);

        // Act
        var outcome = await reader.ReadAsync(new MemoryStream(), TestContext.Current.CancellationToken);

        // Assert
        Assert.False(outcome.Succeeded);
        Assert.Equal(SaveFileDiagnosticKind.MalformedFile, outcome.DiagnosticKind);
        Assert.Equal("The selected save file is invalid or malformed.", outcome.ErrorMessage);
    }

    /// <summary>Verifies that successful parsing returns the parser result.</summary>
    [Fact]
    public async Task Returns_the_parser_result_when_reading_succeeds()
    {
        // Arrange
        var parser = Substitute.For<ISaveFileParser>();
        var expected = new SaveFileReadResult(
            SaveFileKind.GameBoyAdvance,
            new PokedexProgress(1, 1, 1, new HashSet<int> { 1 }, new HashSet<int> { 1 }));
        parser.ParseAsync(Arg.Any<Stream>(), Arg.Any<CancellationToken>())
            .Returns(await new ValueTask<SaveFileReadResult>(expected));
        var reader = new SaveFileReader(parser);

        // Act
        var outcome = await reader.ReadAsync(new MemoryStream(), TestContext.Current.CancellationToken);

        // Assert
        Assert.True(outcome.Succeeded);
        Assert.Same(expected, outcome.Result);
        Assert.Null(outcome.DiagnosticKind);
    }
}
