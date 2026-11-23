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
/// form's entry.
/// </remarks>
public sealed class PkhexSpeciesGameDataProvider : ISpeciesGameDataProvider
{
    // Generation VII games number every Alolan form 1.
    private const byte AlolanForm = 1;

    /// <inheritdoc />
    public SpeciesBaseStats? GetBaseStats(int speciesId, GameFamily game) =>
        GetAgreedValue(speciesId, game, info => new SpeciesBaseStats(info.HP, info.ATK, info.DEF, info.SPA, info.SPD, info.SPE));

    /// <inheritdoc />
    public SpeciesTypes? GetTypes(int speciesId, GameFamily game) =>
        GetAgreedValue(speciesId, game, ToTypes);

    /// <inheritdoc />
    public SpeciesAbilities? GetAbilities(int speciesId, GameFamily game) =>
        GetAgreedValue(speciesId, game, ToAbilities);

    /// <inheritdoc />
    public SpeciesTrainingData? GetTrainingData(int speciesId, GameFamily game) =>
        HasSpecies(speciesId, game)
            ? new SpeciesTrainingData(
                GetAgreedNumber(speciesId, game, info => info.CatchRate),
                GetAgreedValue(speciesId, game, info => new EffortValueYield(info.EV_HP, info.EV_ATK, info.EV_DEF, info.EV_SPA, info.EV_SPD, info.EV_SPE)),
                GetAgreedNumber(speciesId, game, info => info.BaseEXP),
                GetAgreedNumber(speciesId, game, info => (LevelingRate)info.EXPGrowth),
                GetAgreedNumber(speciesId, game, info => info.BaseFriendship))
            : null;

    /// <inheritdoc />
    public GenderRatio? GetGenderRatio(int speciesId, GameFamily game) =>
        GetAgreedValue(speciesId, game, info => GenderRatio.FromGameValue(info.Gender));

    /// <inheritdoc />
    public SpeciesBreedingData? GetBreedingData(int speciesId, GameFamily game) =>
        HasSpecies(speciesId, game)
            ? new SpeciesBreedingData(
                GetAgreedValue(speciesId, game, ToEggGroups),
                GetAgreedNumber(speciesId, game, info => info.HatchCycles * GetStepsPerEggCycle(game)))
            : null;

    /// <summary>
    /// Gets the number of steps in one egg cycle in the games of a family.
    /// </summary>
    /// <param name="game">The family of the save's game.</param>
    /// <returns>256 in Generation III, 255 in Generation IV, and 257 from Generation V on.</returns>
    internal static int GetStepsPerEggCycle(GameFamily game) => game switch
    {
        GameFamily.FireRedLeafGreen or GameFamily.RubySapphireEmerald => 256,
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
    public RegionalForm? GetRegionalForm(int speciesId, GameFamily game) =>
        GetForm(speciesId, game) == AlolanForm ? RegionalForm.Alolan : null;

    /// <inheritdoc />
    public RegionMap? GetRegionMap(GameFamily game) => SchematicRegionMaps.Create(game);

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
        // PKHeX.Core numbers types in the games' order, which PokemonType follows. A single-type species repeats its type.
        var primary = (PokemonType)info.Type1;
        var secondary = (PokemonType)info.Type2;
        return new SpeciesTypes(primary, secondary == primary ? null : secondary);
    }
}
