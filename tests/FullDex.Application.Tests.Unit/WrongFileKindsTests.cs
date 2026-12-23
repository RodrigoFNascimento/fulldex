using Xunit;

namespace FullDex.Application.Tests.Unit;

/// <summary>
/// Verifies which files are recognized by name as something other than a save.
/// </summary>
public sealed class WrongFileKindsTests
{
    /// <summary>Verifies that games, save states, DeSmuME saves, and compressed files are recognized, in any letter case.</summary>
    /// <param name="fileName">The file's name.</param>
    /// <param name="expected">The kind of file.</param>
    [Theory]
    [InlineData("Emerald.gba", WrongFileKind.Game)]
    [InlineData("PLATINUM.NDS", WrongFileKind.Game)]
    [InlineData("Emerald.state", WrongFileKind.SaveState)]
    [InlineData("Emerald.state12", WrongFileKind.SaveState)]
    [InlineData("Emerald.state.auto", WrongFileKind.SaveState)]
    [InlineData("Emerald.ss1", WrongFileKind.SaveState)]
    [InlineData("Black.ds0", WrongFileKind.SaveState)]
    [InlineData("Black.dsv", WrongFileKind.DeSmuMESave)]
    [InlineData("saves.zip", WrongFileKind.Archive)]
    public void Recognizes_files_often_mistaken_for_a_save(string fileName, WrongFileKind expected)
    {
        // Arrange

        // Act
        var kind = WrongFileKinds.Guess(fileName);

        // Assert
        Assert.Equal(expected, kind);
    }

    /// <summary>Verifies that a name that a save can have, or that says nothing, isn't guessed at.</summary>
    /// <param name="fileName">The file's name.</param>
    [Theory]
    [InlineData("Emerald.sav")]
    [InlineData("Emerald.srm")]
    [InlineData("main")]
    [InlineData("notes.auto")]
    [InlineData("theme.ss")]
    [InlineData("theme.ssx")]
    public void Does_not_guess_when_the_name_does_not_tell(string fileName)
    {
        // Arrange

        // Act
        var kind = WrongFileKinds.Guess(fileName);

        // Assert
        Assert.Null(kind);
    }
}
