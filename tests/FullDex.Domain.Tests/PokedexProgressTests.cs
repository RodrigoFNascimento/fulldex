using FullDex.Domain;
using Xunit;

namespace FullDex.Domain.Tests;

public sealed class PokedexProgressTests
{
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
