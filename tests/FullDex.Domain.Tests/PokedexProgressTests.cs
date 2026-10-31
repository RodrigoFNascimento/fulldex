using FullDex.Domain;
using Xunit;

namespace FullDex.Domain.Tests;

/// <summary>
/// Tests the <see cref="PokedexProgress"/> model.
/// </summary>
public sealed class PokedexProgressTests
{
    /// <summary>Verifies that seen and caught species are retained.</summary>
    [Fact]
    public void StoresSeenAndCaughtSpecies()
    {
        // Arrange
        var progress = new PokedexProgress(
            2,
            1,
            10,
            new HashSet<int> { 1, 2 },
            new HashSet<int> { 1 });

        // Act
        var seenCount = progress.SeenCount;
        var caughtSpecies = progress.CaughtSpecies;

        // Assert
        Assert.Equal(2, seenCount);
        Assert.Contains(1, caughtSpecies);
    }
}
