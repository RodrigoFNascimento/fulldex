using FullDex.Domain;
using NSubstitute;
using Xunit;

namespace FullDex.Application.Tests.Unit;

/// <summary>
/// Tests save-file reading outcomes.
/// </summary>
public sealed class SaveFileReaderTests
{
    /// <summary>
    /// Verifies that unsupported files produce a typed diagnostic.
    /// </summary>
    [Fact]
    public async Task Returns_an_unsupported_format_diagnostic_for_unsupported_files()
    {
        // Arrange
        var parser = Substitute.For<ISaveFileParser>();
        parser.ParseAsync(Arg.Any<Stream>(), Arg.Any<CancellationToken>())
            .Returns<SaveFileReadResult>(_ => throw new NotSupportedException());
        var reader = new SaveFileReader(parser);

        // Act
        var outcome = await reader.ReadAsync(new MemoryStream(), TestContext.Current.CancellationToken);

        // Assert
        Assert.False(outcome.Succeeded);
        Assert.Equal(SaveFileDiagnosticKind.UnsupportedFormat, outcome.DiagnosticKind);
    }

    /// <summary>
    /// Verifies that malformed files produce a typed diagnostic.
    /// </summary>
    [Fact]
    public async Task Returns_a_malformed_file_diagnostic_for_invalid_data()
    {
        // Arrange
        var parser = Substitute.For<ISaveFileParser>();
        parser.ParseAsync(Arg.Any<Stream>(), Arg.Any<CancellationToken>())
            .Returns<SaveFileReadResult>(_ => throw new InvalidDataException());
        var reader = new SaveFileReader(parser);

        // Act
        var outcome = await reader.ReadAsync(new MemoryStream(), TestContext.Current.CancellationToken);

        // Assert
        Assert.False(outcome.Succeeded);
        Assert.Equal(SaveFileDiagnosticKind.MalformedFile, outcome.DiagnosticKind);
    }

    /// <summary>
    /// Verifies that successful parsing returns the parser result.
    /// </summary>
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
