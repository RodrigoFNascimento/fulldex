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

    /// <summary>Verifies that the owned count of each species counts every stored Pokémon of it, whatever its form or place.</summary>
    [Fact]
    public void CountsOwnedPokemonOfEachSpecies()
    {
        // Arrange
        var progress = new PokedexProgress(2, 2, 10, new HashSet<int> { 1, 2 }, new HashSet<int> { 1, 2 })
        {
            StoredPokemon = [new StoredPokemon(1, 0, StoragePlace.Party), new StoredPokemon(2, 0, StoragePlace.Box), new StoredPokemon(1, 1, StoragePlace.DayCare)]
        };

        // Act
        var owned = progress.CountOwned();

        // Assert
        Assert.Equal(2, owned[1]);
        Assert.Equal(1, owned[2]);
        Assert.False(owned.ContainsKey(3));
    }
}
