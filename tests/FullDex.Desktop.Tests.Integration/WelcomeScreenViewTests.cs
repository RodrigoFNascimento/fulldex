using FullDex.Application;
using FullDex.Desktop.Resources;
using FullDex.Domain;
using NSubstitute;
using Xunit;

namespace FullDex.Desktop.Tests.Integration;

/// <summary>
/// Verifies which saves on disk the welcome screen lists.
/// </summary>
public sealed class WelcomeScreenViewTests
{
    /// <summary>
    /// Verifies that recent saves that still exist come first, and that a save both recent and found is listed once.
    /// </summary>
    [Fact]
    public async Task Recent_saves_come_first_and_are_listed_once()
    {
        // Arrange
        var folder = Directory.CreateTempSubdirectory("FullDexWelcome").FullName;
        try
        {
            var recent = Path.Combine(folder, "recent.sav");
            var both = Path.Combine(folder, "both.sav");
            File.WriteAllBytes(recent, [0]);
            File.WriteAllBytes(both, [0]);
            var missing = Path.Combine(folder, "missing.sav");
            var locator = Substitute.For<ISaveFileLocator>();
            locator.FindCandidates(Arg.Any<CancellationToken>()).Returns(
            [
                new SaveFileCandidate(both, "RetroArch", new DateTime(2025, 3, 1)),
                new SaveFileCandidate(Path.Combine(folder, "found.srm"), "RetroArch", new DateTime(2025, 2, 1))
            ]);
            var foundSaves = new FoundSavesViewModel();

            // Act
            await foundSaves.FindAsync(
                [missing, recent, both],
                locator,
                (_, _) => Task.FromResult<SaveFileReadResult?>(CreateResult(SaveFileKind.GameBoyAdvance)),
                TestContext.Current.CancellationToken);

            // Assert
            Assert.Equal(["recent.sav", "both.sav", "found.srm"], foundSaves.Saves.Select(save => save.FileName));
            Assert.Equal(
                [UiText.RecentSaveSource, UiText.RecentSaveSource, "RetroArch"],
                foundSaves.Saves.Select(save => save.Source));
        }
        finally
        {
            Directory.Delete(folder, recursive: true);
        }
    }

    private static SaveFileReadResult CreateResult(SaveFileKind kind) => new(
        kind,
        new PokedexProgress(0, 0, 386, new HashSet<int>(), new HashSet<int>()),
        GameFamily.FireRedLeafGreen);
}
