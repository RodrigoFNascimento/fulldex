using Xunit;

namespace FullDex.Domain.Tests.Unit;

/// <summary>
/// Tests the Pokédex completion rewards of each game and the progress toward them.
/// </summary>
public sealed class PokedexRewardsTests
{
    private const int Mew = 151;
    private const int Chikorita = 152;
    private const int Lugia = 249;
    private const int Deoxys = 386;
    private const int Manaphy = 490;
    private const int Magearna = 801;

    /// <summary>
    /// Verifies that every supported game family has at least one reward.
    /// </summary>
    [Fact]
    public void Every_game_family_has_a_reward()
    {
        // Arrange
        var families = Enum.GetValues<GameFamily>();

        // Act
        var rewards = families.Select(family => PokedexRewards.For(family)).ToArray();

        // Assert
        Assert.All(rewards, Assert.NotEmpty);
    }

    /// <summary>
    /// Verifies that each regional reward is for a regional Pokédex of its game family.
    /// </summary>
    [Fact]
    public void Regional_rewards_belong_to_their_game_family()
    {
        // Arrange
        var families = Enum.GetValues<GameFamily>();

        // Act
        var mismatches = families
            .SelectMany(family => PokedexRewards.For(family)
                .Where(reward => reward.Pokedex is { } pokedex && !family.GetRegionalPokedexes().Contains(pokedex))
                .Select(reward => (family, reward.Pokedex)))
            .ToArray();

        // Assert
        Assert.Empty(mismatches);
    }

    /// <summary>
    /// Verifies that the Red, Blue, and Yellow diploma needs 150 species caught, without Mew.
    /// </summary>
    [Fact]
    public void Red_and_blue_diploma_leaves_out_mew()
    {
        // Arrange
        var reward = Assert.Single(PokedexRewards.For(GameFamily.RedBlue));
        var caught = Enumerable.Range(1, 150).ToHashSet();

        // Act
        var progress = reward.Measure(Enumerable.Range(1, 151), Progress(caught: caught));

        // Assert
        Assert.Equal(PokedexRewardKind.Diploma, reward.Kind);
        Assert.Null(reward.Pokedex);
        Assert.Equal(150, progress.Required);
        Assert.True(progress.IsComplete);
    }

    /// <summary>
    /// Verifies that the Diamond and Pearl Sinnoh diploma counts seen species and leaves out Manaphy.
    /// </summary>
    [Fact]
    public void Diamond_and_pearl_sinnoh_diploma_counts_seen_species()
    {
        // Arrange
        var reward = PokedexRewards.For(GameFamily.DiamondPearl)[0];
        int[] sinnoh = [387, 388, Manaphy];

        // Act
        var progress = reward.Measure(sinnoh, Progress(seen: [387], caught: [388]));

        // Assert
        Assert.Equal(RegionalPokedex.OriginalSinnoh, reward.Pokedex);
        Assert.Equal(PokedexRewardCount.Seen, reward.Count);
        Assert.Equal(2, progress.Required);
        Assert.Equal(2, progress.Done);
        Assert.True(progress.IsComplete);
    }

    /// <summary>
    /// Verifies that the Platinum Sinnoh diploma needs Manaphy seen.
    /// </summary>
    [Fact]
    public void Platinum_sinnoh_diploma_needs_manaphy()
    {
        // Arrange
        var reward = PokedexRewards.For(GameFamily.Platinum)[0];

        // Act
        var progress = reward.Measure([387, Manaphy], Progress(seen: [387]));

        // Assert
        Assert.Equal([Manaphy], progress.StillNeeded);
    }

    /// <summary>
    /// Verifies that the Ruby and Sapphire National diploma leaves out Chikorita, and Emerald's leaves out Lugia
    /// instead.
    /// </summary>
    [Fact]
    public void Emerald_and_ruby_sapphire_national_diplomas_differ()
    {
        // Arrange
        var rubySapphire = PokedexRewards.For(GameFamily.RubySapphireEmerald).Single(reward => reward.Pokedex is null);
        var emerald = PokedexRewards.For(GameFamily.RubySapphireEmerald, SaveGame.Emerald).Single(reward => reward.Pokedex is null);

        // Act
        var rubySapphireExcludes = (rubySapphire.ExcludedSpecies.Contains(Chikorita), rubySapphire.ExcludedSpecies.Contains(Lugia));
        var emeraldExcludes = (emerald.ExcludedSpecies.Contains(Chikorita), emerald.ExcludedSpecies.Contains(Lugia));

        // Assert
        Assert.Equal((true, false), rubySapphireExcludes);
        Assert.Equal((false, true), emeraldExcludes);
    }

    /// <summary>
    /// Verifies that Omega Ruby and Alpha Sapphire need Deoxys for the National Pokédex and the Shiny Charm.
    /// </summary>
    [Fact]
    public void Omega_ruby_alpha_sapphire_national_rewards_need_deoxys()
    {
        // Arrange
        var rewards = PokedexRewards.For(GameFamily.OmegaRubyAlphaSapphire);

        // Act
        var national = rewards.Where(reward => reward.Pokedex is null).ToArray();

        // Assert
        Assert.Equal([PokedexRewardKind.Diploma, PokedexRewardKind.ShinyCharm], national.Select(reward => reward.Kind));
        Assert.All(national, reward => Assert.DoesNotContain(Deoxys, reward.ExcludedSpecies));
        Assert.All(national, reward => Assert.Contains(Mew, reward.ExcludedSpecies));
    }

    /// <summary>
    /// Verifies that Sun and Moon give only the Shiny Charm, for the Alola Pokédex without Mythical Pokémon.
    /// </summary>
    [Fact]
    public void Sun_and_moon_give_the_shiny_charm_for_the_alola_pokedex()
    {
        // Arrange
        var reward = Assert.Single(PokedexRewards.For(GameFamily.SunMoon));

        // Act
        var progress = reward.Measure([722, Magearna], Progress(caught: [722]));

        // Assert
        Assert.Equal(PokedexRewardKind.ShinyCharm, reward.Kind);
        Assert.Equal(RegionalPokedex.OriginalAlola, reward.Pokedex);
        Assert.True(progress.IsComplete);
    }

    /// <summary>
    /// Verifies that the species still needed keep Pokédex order and leave out excluded species.
    /// </summary>
    [Fact]
    public void Still_needed_species_keep_pokedex_order()
    {
        // Arrange
        var reward = PokedexRewards.For(GameFamily.FireRedLeafGreen)[0];

        // Act
        var progress = reward.Measure([3, 1, Mew, 2], Progress(caught: [1]));

        // Assert
        Assert.Equal([3, 2], progress.StillNeeded);
        Assert.Equal(3, progress.Required);
        Assert.Equal(1, progress.Done);
    }

    private static PokedexProgress Progress(IReadOnlyCollection<int>? seen = null, IReadOnlyCollection<int>? caught = null)
    {
        var seenSet = (seen ?? []).ToHashSet();
        var caughtSet = (caught ?? []).ToHashSet();
        return new PokedexProgress(seenSet.Count, caughtSet.Count, 809, seenSet, caughtSet);
    }
}
