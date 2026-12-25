using FullDex.Domain;
using NSubstitute;
using Xunit;

namespace FullDex.Application.Tests.Unit;

/// <summary>
/// Tests the cache that builds the species index of each added save's game in the background.
/// </summary>
public sealed class SpeciesGameIndexCacheTests
{
    private const int Ekans = 23;

    /// <summary>
    /// Verifies that saves of the same game share one index, whatever their progress.
    /// </summary>
    [Fact]
    public async Task Saves_of_the_same_game_share_one_index()
    {
        // Arrange
        var provider = CreateProvider();
        var cache = new SpeciesGameIndexCache(provider, "en");
        var first = Open(GameFamily.FireRedLeafGreen, SaveGame.FireRed, caught: [1]);
        var second = Open(GameFamily.FireRedLeafGreen, SaveGame.FireRed, caught: [1, 4]);

        // Act
        var firstIndex = await cache.Get(first)!;
        var secondIndex = await cache.Get(second)!;

        // Assert
        Assert.Same(firstIndex, secondIndex);
        Assert.Same(firstIndex, cache.GetBuilt(second));
        Assert.True(firstIndex.GetAcquisition(Ekans)!.IsObtainable);
        provider.Received(1).GetLocations(Ekans, GameFamily.FireRedLeafGreen, "en", Arg.Any<SaveGame?>());
    }

    /// <summary>
    /// Verifies that each game of a pair has its own index, so a version exclusive counts only in its game.
    /// </summary>
    [Fact]
    public async Task Each_game_of_a_pair_has_its_own_index()
    {
        // Arrange
        var cache = new SpeciesGameIndexCache(CreateProvider(), "en");
        var fireRed = Open(GameFamily.FireRedLeafGreen, SaveGame.FireRed, caught: []);
        var leafGreen = Open(GameFamily.FireRedLeafGreen, SaveGame.LeafGreen, caught: []);

        // Act
        var fireRedIndex = await cache.Get(fireRed)!;
        var leafGreenIndex = await cache.Get(leafGreen)!;

        // Assert
        Assert.True(fireRedIndex.GetAcquisition(Ekans)!.IsObtainable);
        Assert.False(leafGreenIndex.GetAcquisition(Ekans)!.IsObtainable);
    }

    /// <summary>
    /// Verifies that a save without a known game has no index, and that an index isn't returned before it's asked for.
    /// </summary>
    [Fact]
    public void A_save_without_a_game_has_no_index()
    {
        // Arrange
        var cache = new SpeciesGameIndexCache(CreateProvider(), "en");
        var unknown = new SaveFileReadResult(
            SaveFileKind.GameBoyAdvance,
            new PokedexProgress(0, 0, 151, new HashSet<int>(), new HashSet<int>()));
        var notAsked = Open(GameFamily.FireRedLeafGreen, SaveGame.FireRed, caught: []);

        // Act
        var build = cache.Get(LoadedSave.Open(unknown, new Dictionary<string, SaveGame>(), historyStore: null));

        // Assert
        Assert.Null(build);
        Assert.Null(cache.GetBuilt(notAsked));
    }

    private static ISpeciesGameDataProvider CreateProvider()
    {
        var provider = Substitute.For<ISpeciesGameDataProvider>();
        provider.GetLocations(Arg.Any<int>(), Arg.Any<GameFamily>(), Arg.Any<string>(), Arg.Any<SaveGame?>())
            .Returns((IReadOnlyList<SpeciesLocation>?)[]);
        provider.GetLocations(Ekans, GameFamily.FireRedLeafGreen, Arg.Any<string>(), Arg.Any<SaveGame?>())
            .Returns([new SpeciesLocation("Route 4", EncounterMethod.Walking, 6, 12, ["FireRed"], 4, [SaveGame.FireRed])]);
        return provider;
    }

    private static LoadedSave Open(GameFamily family, SaveGame game, IReadOnlyCollection<int> caught)
    {
        var progress = new PokedexProgress(caught.Count, caught.Count, 30, caught.ToHashSet(), caught.ToHashSet());
        var result = new SaveFileReadResult(SaveFileKind.GameBoyAdvance, progress, family, Game: game);
        return LoadedSave.Open(result, new Dictionary<string, SaveGame>(), historyStore: null);
    }
}
