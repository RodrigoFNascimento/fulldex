namespace FullDex.Domain;

/// <summary>
/// Identifies what a game gives for completing a Pokédex.
/// </summary>
public enum PokedexRewardKind
{
    /// <summary>The diploma from the Game Freak lead developer.</summary>
    Diploma,

    /// <summary>The Shiny Charm, a key item that raises the chance of finding Shiny Pokémon.</summary>
    ShinyCharm
}

/// <summary>
/// Identifies whether a Pokédex reward counts species the player has seen or species the player has caught.
/// </summary>
public enum PokedexRewardCount
{
    /// <summary>Every required species must be seen, as for the Sinnoh diplomas.</summary>
    Seen,

    /// <summary>Every required species must be caught.</summary>
    Caught
}

/// <summary>
/// Describes what a game requires for one Pokédex completion reward.
/// </summary>
/// <param name="Kind">What the game gives.</param>
/// <param name="Pokedex">The regional Pokédex to complete, or <see langword="null"/> for the National Pokédex.</param>
/// <param name="Count">Whether the reward counts seen or caught species.</param>
/// <param name="ExcludedSpecies">The species of the Pokédex that the reward doesn't require, such as Mew.</param>
public sealed record PokedexReward(
    PokedexRewardKind Kind,
    RegionalPokedex? Pokedex,
    PokedexRewardCount Count,
    IReadOnlySet<int> ExcludedSpecies)
{
    /// <summary>
    /// Measures a save's progress toward the reward.
    /// </summary>
    /// <param name="pokedexSpecies">The species of the reward's Pokédex, in Pokédex order.</param>
    /// <param name="progress">The save's progress.</param>
    /// <returns>The number of required species, how many of them count, and the species still needed in Pokédex order.</returns>
    public PokedexRewardProgress Measure(IEnumerable<int> pokedexSpecies, PokedexProgress progress)
    {
        ArgumentNullException.ThrowIfNull(pokedexSpecies);
        ArgumentNullException.ThrowIfNull(progress);

        // A caught species counts as seen too.
        bool Counts(int speciesId) => progress.CaughtSpecies.Contains(speciesId)
            || (Count == PokedexRewardCount.Seen && progress.SeenSpecies.Contains(speciesId));
        var required = pokedexSpecies.Where(speciesId => !ExcludedSpecies.Contains(speciesId)).Distinct().ToArray();
        var stillNeeded = required.Where(speciesId => !Counts(speciesId)).ToArray();
        return new PokedexRewardProgress(required.Length, required.Length - stillNeeded.Length, stillNeeded);
    }
}

/// <summary>
/// Describes a save's progress toward a Pokédex reward.
/// </summary>
/// <param name="Required">The number of species the reward requires.</param>
/// <param name="Done">The number of required species that are seen or caught, as the reward counts them.</param>
/// <param name="StillNeeded">The required species that aren't, in Pokédex order.</param>
public sealed record PokedexRewardProgress(int Required, int Done, IReadOnlyList<int> StillNeeded)
{
    /// <summary>
    /// Gets a value indicating whether the save has every species the reward requires.
    /// </summary>
    public bool IsComplete => StillNeeded.Count == 0;
}

/// <summary>
/// Provides the Pokédex completion rewards of each game and the species each one leaves out.
/// </summary>
/// <remarks>
/// The requirements follow the diploma and Shiny Charm tables on Bulbapedia. Mythical Pokémon are usually left out,
/// but not always: Platinum's Sinnoh diploma needs Manaphy seen, and the Omega Ruby and Alpha Sapphire National
/// Pokédex needs Deoxys. FireRed, LeafGreen, Emerald, Diamond, Pearl, and Platinum leave out Lugia and Ho-Oh, and a bug
/// in Ruby and Sapphire leaves out Chikorita. The Sinnoh diplomas of Diamond, Pearl, and Platinum count seen species.
/// The Shiny Charm of Black 2, White 2, X, Y, Omega Ruby, and Alpha Sapphire is given for the same National Pokédex
/// completion as the diploma. Sun, Moon, Ultra Sun, and Ultra Moon give no diploma, and give the Shiny Charm for the
/// Alola Pokédex, without its Mythical Pokémon.
/// </remarks>
public static class PokedexRewards
{
    private const int Mew = 151;
    private const int Chikorita = 152;
    private const int Lugia = 249;
    private const int HoOh = 250;
    private const int Celebi = 251;
    private const int Rayquaza = 384;
    private const int Jirachi = 385;
    private const int Deoxys = 386;
    private const int Manaphy = 490;

    private static readonly int[] GenerationOneTwoMythicals = [Mew, Celebi];
    private static readonly int[] GenerationThreeMythicals = [Jirachi, Deoxys];
    private static readonly int[] GenerationFourMythicals = [489, Manaphy, 491, 492, 493];
    private static readonly int[] GenerationFiveMythicals = [494, 647, 648, 649];
    private static readonly int[] GenerationSixMythicals = [719, 720, 721];
    private static readonly int[] GenerationSevenMythicals = [801, 802, 807, 808, 809];

    /// <summary>
    /// Gets the Pokédex completion rewards of the save's game.
    /// </summary>
    /// <param name="family">The family of the save's game.</param>
    /// <param name="saveGame">
    /// The single game that created the save, which tells Emerald apart from Ruby and Sapphire, or
    /// <see langword="null"/> when the save doesn't record it.
    /// </param>
    /// <returns>The rewards, regional Pokédexes first, in the order the games list them.</returns>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when the game family isn't supported.</exception>
    public static IReadOnlyList<PokedexReward> For(GameFamily family, SaveGame? saveGame = null) => family switch
    {
        GameFamily.RedBlue or GameFamily.Yellow => [National(PokedexRewardKind.Diploma, Mew)],
        GameFamily.GoldSilver or GameFamily.Crystal => [National(PokedexRewardKind.Diploma, Mew, Celebi)],
        GameFamily.RubySapphireEmerald =>
        [
            Regional(RegionalPokedex.Hoenn, PokedexRewardCount.Caught, Jirachi, Deoxys),
            saveGame == SaveGame.Emerald
                ? National(PokedexRewardKind.Diploma, Mew, Lugia, HoOh, Celebi, Jirachi, Deoxys)
                : National(PokedexRewardKind.Diploma, Mew, Chikorita, Celebi, Jirachi, Deoxys)
        ],
        GameFamily.FireRedLeafGreen =>
        [
            Regional(RegionalPokedex.Kanto, PokedexRewardCount.Caught, Mew),
            National(PokedexRewardKind.Diploma, Mew, Lugia, HoOh, Celebi, Jirachi, Deoxys)
        ],
        GameFamily.DiamondPearl =>
        [
            Regional(RegionalPokedex.OriginalSinnoh, PokedexRewardCount.Seen, Manaphy),
            National(PokedexRewardKind.Diploma, [Lugia, HoOh, .. Mythicals(4)])
        ],
        GameFamily.Platinum =>
        [
            Regional(RegionalPokedex.ExtendedSinnoh, PokedexRewardCount.Seen),
            National(PokedexRewardKind.Diploma, [Lugia, HoOh, .. Mythicals(4)])
        ],
        GameFamily.HeartGoldSoulSilver =>
        [
            Regional(RegionalPokedex.UpdatedJohto, PokedexRewardCount.Caught, Mew, Celebi),
            National(PokedexRewardKind.Diploma, Mythicals(4))
        ],
        GameFamily.BlackWhite =>
        [
            Regional(RegionalPokedex.OriginalUnova, PokedexRewardCount.Caught, GenerationFiveMythicals),
            National(PokedexRewardKind.Diploma, Mythicals(5))
        ],
        GameFamily.Black2White2 =>
        [
            Regional(RegionalPokedex.UpdatedUnova, PokedexRewardCount.Caught, GenerationFiveMythicals),
            National(PokedexRewardKind.Diploma, Mythicals(5)),
            National(PokedexRewardKind.ShinyCharm, Mythicals(5))
        ],
        GameFamily.XY =>
        [
            Regional(RegionalPokedex.CentralKalos, PokedexRewardCount.Caught, GenerationSixMythicals),
            Regional(RegionalPokedex.CoastalKalos, PokedexRewardCount.Caught, 144, 145, 146),
            Regional(RegionalPokedex.MountainKalos, PokedexRewardCount.Caught, 150),
            National(PokedexRewardKind.Diploma, Mythicals(6)),
            National(PokedexRewardKind.ShinyCharm, Mythicals(6))
        ],
        GameFamily.OmegaRubyAlphaSapphire =>
        [
            Regional(RegionalPokedex.UpdatedHoenn, PokedexRewardCount.Caught, Rayquaza, Jirachi, Deoxys),
            National(PokedexRewardKind.Diploma, Mythicals(6).Where(speciesId => speciesId != Deoxys).ToArray()),
            National(PokedexRewardKind.ShinyCharm, Mythicals(6).Where(speciesId => speciesId != Deoxys).ToArray())
        ],
        GameFamily.SunMoon => [AlolaShinyCharm(RegionalPokedex.OriginalAlola)],
        GameFamily.UltraSunUltraMoon => [AlolaShinyCharm(RegionalPokedex.UpdatedAlola)],
        _ => throw new ArgumentOutOfRangeException(nameof(family), family, "The game family is not supported.")
    };

    private static PokedexReward Regional(RegionalPokedex pokedex, PokedexRewardCount count, params int[] excluded) =>
        new(PokedexRewardKind.Diploma, pokedex, count, excluded.ToHashSet());

    private static PokedexReward National(PokedexRewardKind kind, params int[] excluded) =>
        new(kind, null, PokedexRewardCount.Caught, excluded.ToHashSet());

    private static PokedexReward AlolaShinyCharm(RegionalPokedex pokedex) =>
        new(PokedexRewardKind.ShinyCharm, pokedex, PokedexRewardCount.Caught, Mythicals(7).ToHashSet());

    // The Mythical Pokémon of every generation up to the given one.
    private static int[] Mythicals(int generation) =>
    [
        .. GenerationOneTwoMythicals,
        .. GenerationThreeMythicals,
        .. generation >= 4 ? GenerationFourMythicals : [],
        .. generation >= 5 ? GenerationFiveMythicals : [],
        .. generation >= 6 ? GenerationSixMythicals : [],
        .. generation >= 7 ? GenerationSevenMythicals : []
    ];
}
