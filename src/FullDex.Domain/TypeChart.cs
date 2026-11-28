namespace FullDex.Domain;

/// <summary>
/// Describes how much damage an attacking type deals to a species.
/// </summary>
/// <param name="AttackingType">The type of the attacking move.</param>
/// <param name="Multiplier">The damage multiplier: 0, 0.25, 0.5, 1, 2, or 4.</param>
public sealed record TypeMatchup(PokemonType AttackingType, double Multiplier);

/// <summary>
/// Contains the type effectiveness rules of a generation.
/// </summary>
/// <remarks>
/// Generation I has no Steel or Dark types. In its chart Bug and Poison are super effective against each other, Ghost
/// has no effect on Psychic, and Ice deals regular damage to Fire. Generations II to V share one chart. Generation VI
/// added the Fairy type and made Steel take regular damage from Ghost and Dark, and Generation VII kept that chart.
/// </remarks>
public sealed class TypeChart
{
    private const double SuperEffective = 2;
    private const double NotVeryEffective = 0.5;
    private const double NoEffect = 0;

    private static readonly PokemonType[] GenerationsTwoToFiveTypes =
    [
        PokemonType.Normal, PokemonType.Fighting, PokemonType.Flying, PokemonType.Poison, PokemonType.Ground,
        PokemonType.Rock, PokemonType.Bug, PokemonType.Ghost, PokemonType.Steel, PokemonType.Fire,
        PokemonType.Water, PokemonType.Grass, PokemonType.Electric, PokemonType.Psychic, PokemonType.Ice,
        PokemonType.Dragon, PokemonType.Dark
    ];

    private static readonly Dictionary<(PokemonType Attacking, PokemonType Defending), double> GenerationsTwoToFiveMultipliers =
        new()
        {
            [(PokemonType.Normal, PokemonType.Rock)] = NotVeryEffective,
            [(PokemonType.Normal, PokemonType.Ghost)] = NoEffect,
            [(PokemonType.Normal, PokemonType.Steel)] = NotVeryEffective,

            [(PokemonType.Fighting, PokemonType.Normal)] = SuperEffective,
            [(PokemonType.Fighting, PokemonType.Flying)] = NotVeryEffective,
            [(PokemonType.Fighting, PokemonType.Poison)] = NotVeryEffective,
            [(PokemonType.Fighting, PokemonType.Rock)] = SuperEffective,
            [(PokemonType.Fighting, PokemonType.Bug)] = NotVeryEffective,
            [(PokemonType.Fighting, PokemonType.Ghost)] = NoEffect,
            [(PokemonType.Fighting, PokemonType.Steel)] = SuperEffective,
            [(PokemonType.Fighting, PokemonType.Psychic)] = NotVeryEffective,
            [(PokemonType.Fighting, PokemonType.Ice)] = SuperEffective,
            [(PokemonType.Fighting, PokemonType.Dark)] = SuperEffective,

            [(PokemonType.Flying, PokemonType.Fighting)] = SuperEffective,
            [(PokemonType.Flying, PokemonType.Rock)] = NotVeryEffective,
            [(PokemonType.Flying, PokemonType.Bug)] = SuperEffective,
            [(PokemonType.Flying, PokemonType.Steel)] = NotVeryEffective,
            [(PokemonType.Flying, PokemonType.Grass)] = SuperEffective,
            [(PokemonType.Flying, PokemonType.Electric)] = NotVeryEffective,

            [(PokemonType.Poison, PokemonType.Poison)] = NotVeryEffective,
            [(PokemonType.Poison, PokemonType.Ground)] = NotVeryEffective,
            [(PokemonType.Poison, PokemonType.Rock)] = NotVeryEffective,
            [(PokemonType.Poison, PokemonType.Ghost)] = NotVeryEffective,
            [(PokemonType.Poison, PokemonType.Steel)] = NoEffect,
            [(PokemonType.Poison, PokemonType.Grass)] = SuperEffective,

            [(PokemonType.Ground, PokemonType.Flying)] = NoEffect,
            [(PokemonType.Ground, PokemonType.Poison)] = SuperEffective,
            [(PokemonType.Ground, PokemonType.Rock)] = SuperEffective,
            [(PokemonType.Ground, PokemonType.Bug)] = NotVeryEffective,
            [(PokemonType.Ground, PokemonType.Steel)] = SuperEffective,
            [(PokemonType.Ground, PokemonType.Fire)] = SuperEffective,
            [(PokemonType.Ground, PokemonType.Grass)] = NotVeryEffective,
            [(PokemonType.Ground, PokemonType.Electric)] = SuperEffective,

            [(PokemonType.Rock, PokemonType.Fighting)] = NotVeryEffective,
            [(PokemonType.Rock, PokemonType.Flying)] = SuperEffective,
            [(PokemonType.Rock, PokemonType.Ground)] = NotVeryEffective,
            [(PokemonType.Rock, PokemonType.Bug)] = SuperEffective,
            [(PokemonType.Rock, PokemonType.Steel)] = NotVeryEffective,
            [(PokemonType.Rock, PokemonType.Fire)] = SuperEffective,
            [(PokemonType.Rock, PokemonType.Ice)] = SuperEffective,

            [(PokemonType.Bug, PokemonType.Fighting)] = NotVeryEffective,
            [(PokemonType.Bug, PokemonType.Flying)] = NotVeryEffective,
            [(PokemonType.Bug, PokemonType.Poison)] = NotVeryEffective,
            [(PokemonType.Bug, PokemonType.Ghost)] = NotVeryEffective,
            [(PokemonType.Bug, PokemonType.Steel)] = NotVeryEffective,
            [(PokemonType.Bug, PokemonType.Fire)] = NotVeryEffective,
            [(PokemonType.Bug, PokemonType.Grass)] = SuperEffective,
            [(PokemonType.Bug, PokemonType.Psychic)] = SuperEffective,
            [(PokemonType.Bug, PokemonType.Dark)] = SuperEffective,

            [(PokemonType.Ghost, PokemonType.Normal)] = NoEffect,
            [(PokemonType.Ghost, PokemonType.Ghost)] = SuperEffective,
            [(PokemonType.Ghost, PokemonType.Steel)] = NotVeryEffective,
            [(PokemonType.Ghost, PokemonType.Psychic)] = SuperEffective,
            [(PokemonType.Ghost, PokemonType.Dark)] = NotVeryEffective,

            [(PokemonType.Steel, PokemonType.Rock)] = SuperEffective,
            [(PokemonType.Steel, PokemonType.Steel)] = NotVeryEffective,
            [(PokemonType.Steel, PokemonType.Fire)] = NotVeryEffective,
            [(PokemonType.Steel, PokemonType.Water)] = NotVeryEffective,
            [(PokemonType.Steel, PokemonType.Electric)] = NotVeryEffective,
            [(PokemonType.Steel, PokemonType.Ice)] = SuperEffective,

            [(PokemonType.Fire, PokemonType.Rock)] = NotVeryEffective,
            [(PokemonType.Fire, PokemonType.Bug)] = SuperEffective,
            [(PokemonType.Fire, PokemonType.Steel)] = SuperEffective,
            [(PokemonType.Fire, PokemonType.Fire)] = NotVeryEffective,
            [(PokemonType.Fire, PokemonType.Water)] = NotVeryEffective,
            [(PokemonType.Fire, PokemonType.Grass)] = SuperEffective,
            [(PokemonType.Fire, PokemonType.Ice)] = SuperEffective,
            [(PokemonType.Fire, PokemonType.Dragon)] = NotVeryEffective,

            [(PokemonType.Water, PokemonType.Ground)] = SuperEffective,
            [(PokemonType.Water, PokemonType.Rock)] = SuperEffective,
            [(PokemonType.Water, PokemonType.Fire)] = SuperEffective,
            [(PokemonType.Water, PokemonType.Water)] = NotVeryEffective,
            [(PokemonType.Water, PokemonType.Grass)] = NotVeryEffective,
            [(PokemonType.Water, PokemonType.Dragon)] = NotVeryEffective,

            [(PokemonType.Grass, PokemonType.Flying)] = NotVeryEffective,
            [(PokemonType.Grass, PokemonType.Poison)] = NotVeryEffective,
            [(PokemonType.Grass, PokemonType.Ground)] = SuperEffective,
            [(PokemonType.Grass, PokemonType.Rock)] = SuperEffective,
            [(PokemonType.Grass, PokemonType.Bug)] = NotVeryEffective,
            [(PokemonType.Grass, PokemonType.Steel)] = NotVeryEffective,
            [(PokemonType.Grass, PokemonType.Fire)] = NotVeryEffective,
            [(PokemonType.Grass, PokemonType.Water)] = SuperEffective,
            [(PokemonType.Grass, PokemonType.Grass)] = NotVeryEffective,
            [(PokemonType.Grass, PokemonType.Dragon)] = NotVeryEffective,

            [(PokemonType.Electric, PokemonType.Flying)] = SuperEffective,
            [(PokemonType.Electric, PokemonType.Ground)] = NoEffect,
            [(PokemonType.Electric, PokemonType.Water)] = SuperEffective,
            [(PokemonType.Electric, PokemonType.Grass)] = NotVeryEffective,
            [(PokemonType.Electric, PokemonType.Electric)] = NotVeryEffective,
            [(PokemonType.Electric, PokemonType.Dragon)] = NotVeryEffective,

            [(PokemonType.Psychic, PokemonType.Fighting)] = SuperEffective,
            [(PokemonType.Psychic, PokemonType.Poison)] = SuperEffective,
            [(PokemonType.Psychic, PokemonType.Steel)] = NotVeryEffective,
            [(PokemonType.Psychic, PokemonType.Psychic)] = NotVeryEffective,
            [(PokemonType.Psychic, PokemonType.Dark)] = NoEffect,

            [(PokemonType.Ice, PokemonType.Flying)] = SuperEffective,
            [(PokemonType.Ice, PokemonType.Ground)] = SuperEffective,
            [(PokemonType.Ice, PokemonType.Steel)] = NotVeryEffective,
            [(PokemonType.Ice, PokemonType.Fire)] = NotVeryEffective,
            [(PokemonType.Ice, PokemonType.Water)] = NotVeryEffective,
            [(PokemonType.Ice, PokemonType.Grass)] = SuperEffective,
            [(PokemonType.Ice, PokemonType.Ice)] = NotVeryEffective,
            [(PokemonType.Ice, PokemonType.Dragon)] = SuperEffective,

            [(PokemonType.Dragon, PokemonType.Steel)] = NotVeryEffective,
            [(PokemonType.Dragon, PokemonType.Dragon)] = SuperEffective,

            [(PokemonType.Dark, PokemonType.Fighting)] = NotVeryEffective,
            [(PokemonType.Dark, PokemonType.Ghost)] = SuperEffective,
            [(PokemonType.Dark, PokemonType.Steel)] = NotVeryEffective,
            [(PokemonType.Dark, PokemonType.Psychic)] = SuperEffective,
            [(PokemonType.Dark, PokemonType.Dark)] = NotVeryEffective
        };

    private static readonly TypeChart GenerationOne = new(
        GenerationsTwoToFiveTypes.Where(type => type is not (PokemonType.Steel or PokemonType.Dark)).ToArray(),
        CreateGenerationOneMultipliers());

    private static readonly TypeChart GenerationsTwoToFive = new(GenerationsTwoToFiveTypes, GenerationsTwoToFiveMultipliers);

    private static readonly TypeChart GenerationsSixAndSeven = new(
        [.. GenerationsTwoToFiveTypes, PokemonType.Fairy],
        CreateGenerationSixMultipliers());

    private readonly IReadOnlyList<PokemonType> types;
    private readonly IReadOnlyDictionary<(PokemonType Attacking, PokemonType Defending), double> multipliers;

    private TypeChart(
        IReadOnlyList<PokemonType> types,
        IReadOnlyDictionary<(PokemonType Attacking, PokemonType Defending), double> multipliers)
    {
        this.types = types;
        this.multipliers = multipliers;
    }

    /// <summary>
    /// Gets the types of the chart's generation, in type order.
    /// </summary>
    public IReadOnlyList<PokemonType> Types => types;

    /// <summary>
    /// Gets the type chart of a generation.
    /// </summary>
    /// <param name="generation">The generation number, from 1 to 7.</param>
    /// <returns>The type chart of the generation.</returns>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when the generation has no supported chart.</exception>
    public static TypeChart ForGeneration(int generation) => generation switch
    {
        1 => GenerationOne,
        >= 2 and <= 5 => GenerationsTwoToFive,
        6 or 7 => GenerationsSixAndSeven,
        _ => throw new ArgumentOutOfRangeException(nameof(generation), generation, "The generation has no supported type chart.")
    };

    /// <summary>
    /// Gets the type chart of the games of a family.
    /// </summary>
    /// <param name="game">The family of the save's game.</param>
    /// <returns>The type chart of the game's generation.</returns>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when the game family isn't supported.</exception>
    public static TypeChart ForGame(GameFamily game) => game switch
    {
        GameFamily.RedBlue or GameFamily.Yellow => GenerationOne,
        GameFamily.GoldSilver
            or GameFamily.Crystal
            or GameFamily.FireRedLeafGreen
            or GameFamily.RubySapphireEmerald
            or GameFamily.DiamondPearl
            or GameFamily.Platinum
            or GameFamily.HeartGoldSoulSilver
            or GameFamily.BlackWhite
            or GameFamily.Black2White2 => GenerationsTwoToFive,
        GameFamily.XY
            or GameFamily.OmegaRubyAlphaSapphire
            or GameFamily.SunMoon
            or GameFamily.UltraSunUltraMoon => GenerationsSixAndSeven,
        _ => throw new ArgumentOutOfRangeException(nameof(game), game, "The game family is not supported.")
    };

    /// <summary>
    /// Gets the damage multiplier of each attacking type of the chart against a species, in type order.
    /// </summary>
    /// <param name="defendingTypes">The one or two types of the species.</param>
    /// <returns>One matchup per attacking type of the generation.</returns>
    /// <exception cref="ArgumentException">Thrown when the species has a type the chart doesn't have.</exception>
    public IReadOnlyList<TypeMatchup> GetMatchupsAgainst(IReadOnlyCollection<PokemonType> defendingTypes)
    {
        ArgumentNullException.ThrowIfNull(defendingTypes);
        if (defendingTypes.Any(type => !types.Contains(type)))
        {
            throw new ArgumentException("The species has a type that the chart doesn't have.", nameof(defendingTypes));
        }

        return types
            .Select(attacking => new TypeMatchup(
                attacking,
                defendingTypes.Distinct().Aggregate(1.0, (product, defending) => product * GetMultiplier(attacking, defending))))
            .ToArray();
    }

    private static Dictionary<(PokemonType Attacking, PokemonType Defending), double> CreateGenerationOneMultipliers()
    {
        var multipliers = GenerationsTwoToFiveMultipliers
            .Where(entry => entry.Key.Attacking is not (PokemonType.Steel or PokemonType.Dark)
                && entry.Key.Defending is not (PokemonType.Steel or PokemonType.Dark))
            .ToDictionary(entry => entry.Key, entry => entry.Value);
        multipliers[(PokemonType.Bug, PokemonType.Poison)] = SuperEffective;
        multipliers[(PokemonType.Poison, PokemonType.Bug)] = SuperEffective;
        multipliers[(PokemonType.Ghost, PokemonType.Psychic)] = NoEffect;
        multipliers.Remove((PokemonType.Ice, PokemonType.Fire));
        return multipliers;
    }

    private static Dictionary<(PokemonType Attacking, PokemonType Defending), double> CreateGenerationSixMultipliers()
    {
        var multipliers = new Dictionary<(PokemonType Attacking, PokemonType Defending), double>(GenerationsTwoToFiveMultipliers);
        multipliers.Remove((PokemonType.Ghost, PokemonType.Steel));
        multipliers.Remove((PokemonType.Dark, PokemonType.Steel));

        multipliers[(PokemonType.Fairy, PokemonType.Fighting)] = SuperEffective;
        multipliers[(PokemonType.Fairy, PokemonType.Poison)] = NotVeryEffective;
        multipliers[(PokemonType.Fairy, PokemonType.Steel)] = NotVeryEffective;
        multipliers[(PokemonType.Fairy, PokemonType.Fire)] = NotVeryEffective;
        multipliers[(PokemonType.Fairy, PokemonType.Dragon)] = SuperEffective;
        multipliers[(PokemonType.Fairy, PokemonType.Dark)] = SuperEffective;

        multipliers[(PokemonType.Fighting, PokemonType.Fairy)] = NotVeryEffective;
        multipliers[(PokemonType.Poison, PokemonType.Fairy)] = SuperEffective;
        multipliers[(PokemonType.Bug, PokemonType.Fairy)] = NotVeryEffective;
        multipliers[(PokemonType.Steel, PokemonType.Fairy)] = SuperEffective;
        multipliers[(PokemonType.Fire, PokemonType.Fairy)] = NotVeryEffective;
        multipliers[(PokemonType.Dragon, PokemonType.Fairy)] = NoEffect;
        multipliers[(PokemonType.Dark, PokemonType.Fairy)] = NotVeryEffective;
        return multipliers;
    }

    private double GetMultiplier(PokemonType attacking, PokemonType defending) =>
        multipliers.TryGetValue((attacking, defending), out var multiplier) ? multiplier : 1;
}
