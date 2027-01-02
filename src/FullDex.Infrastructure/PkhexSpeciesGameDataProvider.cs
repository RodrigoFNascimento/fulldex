using FullDex.Application;
using FullDex.Domain;
using PKHeX.Core;
using EvolutionChain = FullDex.Application.EvolutionChain;

namespace FullDex.Infrastructure;

/// <summary>
/// Reads per-game species reference data from the personal tables bundled with PKHeX.Core.
/// </summary>
/// <remarks>
/// A game family can include games whose tables differ, such as Deoxys in FireRed and LeafGreen. The save
/// doesn't say which of those games created it, so a value is left out when the tables disagree on it. A species
/// with a regional form that the game marks as the local variant, such as Alolan Rattata in Sun and Moon, reads that
/// form's entry. Game Boy games have no abilities or effort values, and Generation I games also have no genders, eggs,
/// or friendship, so that data is left out of their species. The Generation I single Special stat fills both special
/// stats.
/// </remarks>
public sealed class PkhexSpeciesGameDataProvider : ISpeciesGameDataProvider
{
    // Generation VII games number every Alolan form 1.
    private const byte AlolanForm = 1;

    /// <inheritdoc />
    public SpeciesBaseStats? GetBaseStats(int speciesId, GameFamily game) =>
        GetAgreedValue(speciesId, game, info => new SpeciesBaseStats(
            info.HP, info.ATK, info.DEF, info.SPA, info.SPD, info.SPE, HasSingleSpecial: IsGenerationOne(game)));

    /// <inheritdoc />
    public SpeciesTypes? GetTypes(int speciesId, GameFamily game) =>
        GetAgreedValue(speciesId, game, ToTypes);

    /// <inheritdoc />
    public SpeciesAbilities? GetAbilities(int speciesId, GameFamily game) =>
        IsGameBoy(game) ? null : GetAgreedValue(speciesId, game, ToAbilities);

    /// <inheritdoc />
    public string? GetAbilityName(int abilityId, string languageCode)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(languageCode);
        var names = GameInfo.GetStrings(languageCode.ToLowerInvariant()).abilitylist;
        return abilityId > 0 && abilityId < names.Length && !string.IsNullOrWhiteSpace(names[abilityId]) ? names[abilityId] : null;
    }

    /// <inheritdoc />
    public SpeciesTrainingData? GetTrainingData(int speciesId, GameFamily game) =>
        HasSpecies(speciesId, game)
            ? new SpeciesTrainingData(
                GetAgreedNumber(speciesId, game, info => info.CatchRate),
                IsGameBoy(game)
                    ? null
                    : GetAgreedValue(speciesId, game, info => new EffortValueYield(info.EV_HP, info.EV_ATK, info.EV_DEF, info.EV_SPA, info.EV_SPD, info.EV_SPE)),
                GetAgreedNumber(speciesId, game, info => info.BaseEXP),
                GetAgreedNumber(speciesId, game, info => (LevelingRate)info.EXPGrowth),
                IsGenerationOne(game) ? null : GetAgreedNumber(speciesId, game, info => info.BaseFriendship))
            : null;

    /// <inheritdoc />
    public GenderRatio? GetGenderRatio(int speciesId, GameFamily game) =>
        IsGenerationOne(game) ? null : GetAgreedValue(speciesId, game, info => GenderRatio.FromGameValue(info.Gender));

    /// <inheritdoc />
    public SpeciesBreedingData? GetBreedingData(int speciesId, GameFamily game) =>
        HasSpecies(speciesId, game) && !IsGenerationOne(game)
            ? new SpeciesBreedingData(
                GetAgreedValue(speciesId, game, ToEggGroups),
                GetAgreedNumber(speciesId, game, info => info.HatchCycles * GetStepsPerEggCycle(game)))
            : null;

    /// <summary>
    /// Gets the number of steps in one egg cycle in the games of a family.
    /// </summary>
    /// <param name="game">The family of the save's game.</param>
    /// <returns>256 in Generations II and III, 255 in Generation IV, and 257 from Generation V on.</returns>
    internal static int GetStepsPerEggCycle(GameFamily game) => game switch
    {
        GameFamily.GoldSilver or GameFamily.Crystal or GameFamily.FireRedLeafGreen or GameFamily.RubySapphireEmerald => 256,
        GameFamily.DiamondPearl or GameFamily.Platinum or GameFamily.HeartGoldSoulSilver => 255,
        GameFamily.BlackWhite
            or GameFamily.Black2White2
            or GameFamily.XY
            or GameFamily.OmegaRubyAlphaSapphire
            or GameFamily.SunMoon
            or GameFamily.UltraSunUltraMoon => 257,
        _ => throw new ArgumentOutOfRangeException(nameof(game), game, "The game family is not supported.")
    };

    /// <inheritdoc />
    public EvolutionChain? GetEvolutionChain(int speciesId, GameFamily game, string languageCode, SaveGame? saveGame = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(languageCode);
        var tables = GetTables(game);
        return tables.Length > 0
            ? PkhexEvolutionChains.Create(
                speciesId,
                game,
                saveGame,
                tables.Min(table => table.MaxSpeciesID),
                languageCode.ToLowerInvariant(),
                species => GetForm(species, game))
            : null;
    }

    /// <inheritdoc />
    public SpeciesLearnset? GetLearnset(int speciesId, GameFamily game, string languageCode)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(languageCode);
        var tables = GetTables(game);
        return tables.Length > 0
            ? PkhexLearnsets.Create(speciesId, GetForm(speciesId, game), game, tables.Min(table => table.MaxSpeciesID), languageCode.ToLowerInvariant())
            : null;
    }

    /// <inheritdoc />
    public IReadOnlyList<SpeciesLocation>? GetLocations(int speciesId, GameFamily game, string languageCode, SaveGame? saveGame = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(languageCode);
        var tables = GetTables(game);
        return tables.Length > 0
            ? PkhexLocations.Create(speciesId, GetForm(speciesId, game), game, saveGame, tables.Min(table => table.MaxSpeciesID), languageCode.ToLowerInvariant())
            : null;
    }

    /// <inheritdoc />
    public bool HasEvent(int speciesId, GameFamily game, SaveGame? saveGame = null)
    {
        var tables = GetTables(game);
        return tables.Length > 0
            && PkhexLocations.HasEvent(speciesId, GetForm(speciesId, game), game, saveGame, tables.Min(table => table.MaxSpeciesID));
    }

    /// <inheritdoc />
    public bool IsShinyLocked(int speciesId, GameFamily game, SaveGame? saveGame = null)
    {
        var tables = GetTables(game);
        return tables.Length > 0
            && PkhexLocations.IsShinyLocked(speciesId, GetForm(speciesId, game), game, saveGame, tables.Min(table => table.MaxSpeciesID));
    }

    /// <inheritdoc />
    public RegionalForm? GetRegionalForm(int speciesId, GameFamily game) =>
        GetForm(speciesId, game) == AlolanForm ? RegionalForm.Alolan : null;

    /// <inheritdoc />
    public string? GetFormName(int speciesId, int form, GameFamily game, string languageCode)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(languageCode);
        if (!HasSpecies(speciesId, game) || form < 0)
        {
            return null;
        }

        var strings = GameInfo.GetStrings(languageCode.ToLowerInvariant());
        var names = FormConverter.GetFormList((ushort)speciesId, strings.types, strings.forms, GameInfo.GenderSymbolASCII, GetContext(game));
        return form < names.Length && !string.IsNullOrWhiteSpace(names[form]) ? names[form] : null;
    }

    /// <inheritdoc />
    public RegionMap? GetRegionMap(GameFamily game) => SchematicRegionMaps.Create(game);

    private static EntityContext GetContext(GameFamily game) => game.GetGeneration() switch
    {
        1 => EntityContext.Gen1,
        2 => EntityContext.Gen2,
        3 => EntityContext.Gen3,
        4 => EntityContext.Gen4,
        5 => EntityContext.Gen5,
        6 => EntityContext.Gen6,
        _ => EntityContext.Gen7
    };

    /// <summary>
    /// Gets the form whose data the save's game shows for a species: its regional form when the game marks one as the
    /// local variant, and its regular form otherwise.
    /// </summary>
    /// <param name="speciesId">The stable national species identifier.</param>
    /// <param name="game">The family of the save's game.</param>
    /// <returns>The form number, 0 for the regular form.</returns>
    internal static byte GetForm(int speciesId, GameFamily game) =>
        HasSpecies(speciesId, game)
        && GetTables(game).All(table => table[(ushort)speciesId].FormCount > AlolanForm
            && table.GetFormEntry((ushort)speciesId, AlolanForm) is PersonalInfo7 { LocalVariant: true })
            ? AlolanForm
            : (byte)0;

    // Red, Blue, and Yellow have one Special stat, which PKHeX.Core returns as both special stats, and no genders, eggs,
    // or friendship, although their tables return placeholder values for them.
    private static bool IsGenerationOne(GameFamily game) => game is GameFamily.RedBlue or GameFamily.Yellow;

    // The Game Boy games have no abilities, and their effort value fields hold the base stats, which these games use as
    // stat experience.
    private static bool IsGameBoy(GameFamily game) =>
        IsGenerationOne(game) || game is GameFamily.GoldSilver or GameFamily.Crystal;

    private static bool HasSpecies(int speciesId, GameFamily game)
    {
        var tables = GetTables(game);
        return tables.Length > 0 && tables.All(table => speciesId > 0 && speciesId <= table.MaxSpeciesID);
    }

    private static T? GetAgreedValue<T>(int speciesId, GameFamily game, Func<IPersonalInfo, T> read)
        where T : class
    {
        var values = ReadAll(speciesId, game, read);
        return values.Count > 0 && values.All(value => value.Equals(values[0])) ? values[0] : null;
    }

    private static T? GetAgreedNumber<T>(int speciesId, GameFamily game, Func<IPersonalInfo, T> read)
        where T : struct
    {
        var values = ReadAll(speciesId, game, read);
        return values.Count > 0 && values.All(value => value.Equals(values[0])) ? values[0] : null;
    }

    private static List<T> ReadAll<T>(int speciesId, GameFamily game, Func<IPersonalInfo, T> read) =>
        HasSpecies(speciesId, game)
            ? GetTables(game).Select(table => read(table.GetFormEntry((ushort)speciesId, GetForm(speciesId, game)))).ToList()
            : [];

    private static IPersonalTable[] GetTables(GameFamily game) => game switch
    {
        GameFamily.RedBlue => [PersonalTable.RB],
        GameFamily.Yellow => [PersonalTable.Y],
        GameFamily.GoldSilver => [PersonalTable.GS],
        GameFamily.Crystal => [PersonalTable.C],
        GameFamily.FireRedLeafGreen => [PersonalTable.FR, PersonalTable.LG],
        GameFamily.RubySapphireEmerald => [PersonalTable.RS, PersonalTable.E],
        GameFamily.DiamondPearl => [PersonalTable.DP],
        GameFamily.Platinum => [PersonalTable.Pt],
        GameFamily.HeartGoldSoulSilver => [PersonalTable.HGSS],
        GameFamily.BlackWhite => [PersonalTable.BW],
        GameFamily.Black2White2 => [PersonalTable.B2W2],
        GameFamily.XY => [PersonalTable.XY],
        GameFamily.OmegaRubyAlphaSapphire => [PersonalTable.AO],
        GameFamily.SunMoon => [PersonalTable.SM],
        GameFamily.UltraSunUltraMoon => [PersonalTable.USUM],
        _ => []
    };

    private static SpeciesAbilities ToAbilities(IPersonalInfo info)
    {
        // A species with one regular ability repeats it in both slots. Only Generation V and later tables have a hidden ability.
        var regular = new[] { info.GetAbilityAtIndex(0), info.GetAbilityAtIndex(1) }
            .Where(ability => ability > 0)
            .Distinct()
            .ToArray();
        var hidden = info is IPersonalAbility12H { AbilityH: > 0 } withHidden ? withHidden.AbilityH : (int?)null;
        return new SpeciesAbilities(regular, hidden);
    }

    private static SpeciesEggGroups ToEggGroups(IPersonalInfo info)
    {
        // A species in one egg group repeats it in both slots.
        var first = (Domain.EggGroup)info.EggGroup1;
        var second = (Domain.EggGroup)info.EggGroup2;
        return new SpeciesEggGroups(first, second == first ? null : second);
    }

    private static SpeciesTypes ToTypes(IPersonalInfo info)
    {
        // From Generation III on, PKHeX.Core numbers types in the games' order, which PokemonType follows. The Game Boy
        // tables keep the cartridge's own numbers. A single-type species repeats its type.
        var isGameBoy = info is PersonalInfo1 or PersonalInfo2;
        var primary = isGameBoy ? FromGameBoyType(info.Type1) : (PokemonType)info.Type1;
        var secondary = isGameBoy ? FromGameBoyType(info.Type2) : (PokemonType)info.Type2;
        return new SpeciesTypes(primary, secondary == primary ? null : secondary);
    }

    /// <summary>
    /// Converts a type number of the Game Boy cartridges to a type.
    /// </summary>
    /// <param name="type">The cartridge's type number, for example 20 for Fire.</param>
    /// <returns>The type.</returns>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when the number isn't a Game Boy type.</exception>
    internal static PokemonType FromGameBoyType(byte type) => type switch
    {
        0 => PokemonType.Normal,
        1 => PokemonType.Fighting,
        2 => PokemonType.Flying,
        3 => PokemonType.Poison,
        4 => PokemonType.Ground,
        5 => PokemonType.Rock,
        7 => PokemonType.Bug,
        8 => PokemonType.Ghost,
        9 => PokemonType.Steel,
        20 => PokemonType.Fire,
        21 => PokemonType.Water,
        22 => PokemonType.Grass,
        23 => PokemonType.Electric,
        24 => PokemonType.Psychic,
        25 => PokemonType.Ice,
        26 => PokemonType.Dragon,
        27 => PokemonType.Dark,
        _ => throw new ArgumentOutOfRangeException(nameof(type), type, "The number isn't a Game Boy type.")
    };
}
