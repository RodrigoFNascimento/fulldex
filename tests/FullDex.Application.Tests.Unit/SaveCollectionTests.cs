using FullDex.Domain;
using Xunit;

namespace FullDex.Application.Tests.Unit;

/// <summary>
/// Tests how the saves the player added are kept and combined into one National Pokédex.
/// </summary>
public sealed class SaveCollectionTests
{
    /// <summary>
    /// Verifies that saves keep the order they were added in.
    /// </summary>
    [Fact]
    public void Add_keeps_the_order_of_the_saves()
    {
        // Arrange
        var collection = new SaveCollection(StringComparer.OrdinalIgnoreCase);

        // Act
        collection.Add("/saves/red.sav", Open(GameFamily.RedBlue, 151, caught: [1]));
        collection.Add("/saves/gold.sav", Open(GameFamily.GoldSilver, 251, caught: [152]));

        // Assert
        Assert.Equal(["/saves/red.sav", "/saves/gold.sav"], collection.Saves.Select(collected => collected.Path));
        Assert.True(collection.Contains("/SAVES/GOLD.SAV"));
    }

    /// <summary>
    /// Verifies that adding a path again replaces its save in place, using the path comparer.
    /// </summary>
    [Fact]
    public void Add_replaces_the_save_with_the_same_path()
    {
        // Arrange
        var collection = new SaveCollection(StringComparer.OrdinalIgnoreCase);
        collection.Add("/saves/red.sav", Open(GameFamily.RedBlue, 151, caught: [1]));
        collection.Add("/saves/gold.sav", Open(GameFamily.GoldSilver, 251, caught: [152]));
        var reread = Open(GameFamily.RedBlue, 151, caught: [1, 4]);

        // Act
        collection.Add("/SAVES/RED.SAV", reread);

        // Assert
        Assert.Equal(2, collection.Saves.Count);
        Assert.Same(reread, collection.Saves[0].Save);
    }

    /// <summary>
    /// Verifies that removing a save leaves the others, and that removing a path not in the collection does nothing.
    /// </summary>
    [Fact]
    public void Remove_takes_out_only_the_save_with_the_path()
    {
        // Arrange
        var collection = new SaveCollection(StringComparer.Ordinal);
        collection.Add("/saves/red.sav", Open(GameFamily.RedBlue, 151, caught: [1]));
        collection.Add("/saves/gold.sav", Open(GameFamily.GoldSilver, 251, caught: [152]));

        // Act
        var removed = collection.Remove("/saves/red.sav");
        var removedAgain = collection.Remove("/saves/red.sav");

        // Assert
        Assert.True(removed);
        Assert.False(removedAgain);
        Assert.Equal(["/saves/gold.sav"], collection.Saves.Select(collected => collected.Path));
    }

    /// <summary>
    /// Verifies that the combined progress counts each species once, across every save, up to the highest species
    /// number.
    /// </summary>
    [Fact]
    public void CombineProgress_joins_the_species_of_every_save()
    {
        // Arrange
        var collection = new SaveCollection(StringComparer.Ordinal);
        collection.Add("/saves/red.sav", Open(GameFamily.RedBlue, 151, caught: [1, 4], seen: [7]));
        collection.Add("/saves/gold.sav", Open(GameFamily.GoldSilver, 251, caught: [4, 152], seen: [1, 155]));

        // Act
        var progress = collection.CombineProgress();

        // Assert
        Assert.Equal(251, progress.TotalSpecies);
        Assert.Equal([1, 4, 152], progress.CaughtSpecies.Order());
        Assert.Equal([1, 4, 7, 152, 155], progress.SeenSpecies.Order());
        Assert.Equal(3, progress.CaughtCount);
        Assert.Equal(5, progress.SeenCount);
    }

    /// <summary>
    /// Verifies that the combined progress counts a caught species as seen, even when a save records it only as caught.
    /// </summary>
    [Fact]
    public void CombineProgress_counts_caught_species_as_seen()
    {
        // Arrange
        var collection = new SaveCollection(StringComparer.Ordinal);
        var progress = new PokedexProgress(0, 1, 151, new HashSet<int>(), new HashSet<int> { 25 });
        collection.Add("/saves/red.sav", LoadedSave.Open(
            new SaveFileReadResult(SaveFileKind.GameBoy, progress, GameFamily.RedBlue),
            new Dictionary<string, SaveGame>(),
            historyStore: null));

        // Act
        var combined = collection.CombineProgress();

        // Assert
        Assert.Contains(25, combined.SeenSpecies);
    }

    /// <summary>
    /// Verifies that the combined progress holds the Pokémon of every save, so its owned counts add up.
    /// </summary>
    [Fact]
    public void CombineProgress_adds_up_the_owned_pokemon()
    {
        // Arrange
        var collection = new SaveCollection(StringComparer.Ordinal);
        collection.Add("/saves/red.sav", Open(GameFamily.RedBlue, 151, caught: [25], owned: [25, 25]));
        collection.Add("/saves/gold.sav", Open(GameFamily.GoldSilver, 251, caught: [25, 152], owned: [25, 152]));

        // Act
        var owned = collection.CombineProgress().CountOwned();

        // Assert
        Assert.Equal(3, owned[25]);
        Assert.Equal(1, owned[152]);
    }

    /// <summary>
    /// Verifies that an empty collection combines into an empty Pokédex.
    /// </summary>
    [Fact]
    public void CombineProgress_of_no_saves_is_empty()
    {
        // Arrange
        var collection = new SaveCollection(StringComparer.Ordinal);

        // Act
        var progress = collection.CombineProgress();

        // Assert
        Assert.Equal(0, progress.TotalSpecies);
        Assert.Empty(progress.SeenSpecies);
        Assert.Empty(progress.StoredPokemon);
    }

    /// <summary>
    /// Verifies that the saves that caught and that own a species are found apart, because a caught species may have
    /// been traded away.
    /// </summary>
    [Fact]
    public void FindSavesThatCaught_and_FindSavesThatOwn_tell_caught_from_owned()
    {
        // Arrange
        var collection = new SaveCollection(StringComparer.Ordinal);
        collection.Add("/saves/red.sav", Open(GameFamily.RedBlue, 151, caught: [64]));
        collection.Add("/saves/gold.sav", Open(GameFamily.GoldSilver, 251, caught: [64], owned: [64]));

        // Act
        var caughtIn = collection.FindSavesThatCaught(64);
        var ownedIn = collection.FindSavesThatOwn(64);

        // Assert
        Assert.Equal(["/saves/red.sav", "/saves/gold.sav"], caughtIn.Select(collected => collected.Path));
        Assert.Equal(["/saves/gold.sav"], ownedIn.Select(collected => collected.Path));
    }

    /// <summary>
    /// Verifies that only saves whose game can get the species are found, and that unknown acquisitions are skipped.
    /// </summary>
    [Fact]
    public void FindSavesThatCanGet_keeps_the_saves_whose_game_can_get_the_species()
    {
        // Arrange
        var collection = new SaveCollection(StringComparer.Ordinal);
        collection.Add("/saves/red.sav", Open(GameFamily.RedBlue, 151, caught: []));
        collection.Add("/saves/gold.sav", Open(GameFamily.GoldSilver, 251, caught: []));
        collection.Add("/saves/crystal.sav", Open(GameFamily.Crystal, 251, caught: []));
        var wild = Acquisition(SpeciesSource.Wild);
        var acquisitions = new Dictionary<string, SpeciesAcquisition?>
        {
            ["/saves/red.sav"] = Acquisition(SpeciesSource.AnotherGame),
            ["/saves/gold.sav"] = wild,
            ["/saves/crystal.sav"] = null
        };

        // Act
        var found = collection.FindSavesThatCanGet(152, (collected, _) => acquisitions[collected.Path]);

        // Assert
        var only = Assert.Single(found);
        Assert.Equal("/saves/gold.sav", only.Save.Path);
        Assert.Same(wild, only.Acquisition);
    }

    private static SpeciesAcquisition Acquisition(SpeciesSource source) => new([source], null, [], [], false);

    private static LoadedSave Open(
        GameFamily family,
        int totalSpecies,
        IReadOnlyCollection<int> caught,
        IReadOnlyCollection<int>? seen = null,
        IReadOnlyCollection<int>? owned = null)
    {
        // As in the saves, every caught species is also seen.
        var seenSet = caught.Concat(seen ?? []).ToHashSet();
        var progress = new PokedexProgress(seenSet.Count, caught.Count, totalSpecies, seenSet, caught.ToHashSet())
        {
            StoredPokemon = [.. (owned ?? []).Select(speciesId => new StoredPokemon(speciesId, 0, StoragePlace.Box))]
        };
        return LoadedSave.Open(
            new SaveFileReadResult(SaveFileKind.GameBoy, progress, family),
            new Dictionary<string, SaveGame>(),
            historyStore: null);
    }
}
