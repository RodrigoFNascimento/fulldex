using Xunit;

namespace FullDex.Domain.Tests.Unit;

/// <summary>
/// Tests the <see cref="PokedexProgress"/> model.
/// </summary>
public sealed class PokedexProgressTests
{
    /// <summary>
    /// Verifies that seen and caught species are retained.
    /// </summary>
    [Fact]
    public void Progress_keeps_seen_and_caught_species()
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

    /// <summary>
    /// Verifies that the owned count of each species counts every stored Pokémon of it, whatever its form or place.
    /// </summary>
    [Fact]
    public void Owned_count_includes_every_form_and_place_of_a_species()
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

    /// <summary>
    /// Verifies that an item counts in the bag and the PC and when an owned Pokémon holds it.
    /// </summary>
    [Fact]
    public void Item_count_includes_items_held_by_owned_pokemon()
    {
        // Arrange
        const int thunderStone = 96;
        const int metalCoat = 199;
        const int moonStone = 94;
        var progress = new PokedexProgress(2, 2, 10, new HashSet<int> { 25, 95 }, new HashSet<int> { 25, 95 })
        {
            Items = new Dictionary<int, int> { [thunderStone] = 2 },
            StoredPokemon =
            [
                new StoredPokemon(25, 0, StoragePlace.Party, HeldItemId: thunderStone),
                new StoredPokemon(95, 0, StoragePlace.Box, HeldItemId: metalCoat)
            ]
        };

        // Act
        var thunderStones = progress.CountItem(thunderStone);
        var metalCoats = progress.CountItem(metalCoat);
        var moonStones = progress.CountItem(moonStone);
        var noItem = progress.CountItem(0);

        // Assert
        Assert.Equal(3, thunderStones);
        Assert.Equal(1, metalCoats);
        Assert.Equal(0, moonStones);
        Assert.Equal(0, noItem);
    }
}
