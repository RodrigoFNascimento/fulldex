using FullDex.Application;
using FullDex.Domain;
using PKHeX.Core;
using EvolutionChain = FullDex.Application.EvolutionChain;

namespace FullDex.Infrastructure;

/// <summary>
/// Reads per-game species reference data from the personal tables bundled with PKHeX.Core.
/// </summary>
/// <remarks>
/// A regional Pokédex can be shared by games whose tables differ, such as Deoxys in FireRed and LeafGreen. The save
/// doesn't say which of those games created it, so a value is left out when the tables disagree on it.
/// </remarks>
public sealed class PkhexSpeciesGameDataProvider : ISpeciesGameDataProvider
{
    /// <inheritdoc />
    public SpeciesBaseStats? GetBaseStats(int speciesId, RegionalPokedex game) =>
        GetAgreedValue(speciesId, game, info => new SpeciesBaseStats(info.HP, info.ATK, info.DEF, info.SPA, info.SPD, info.SPE));

    /// <inheritdoc />
    public SpeciesTypes? GetTypes(int speciesId, RegionalPokedex game) =>
        GetAgreedValue(speciesId, game, ToTypes);

    /// <inheritdoc />
    public SpeciesAbilities? GetAbilities(int speciesId, RegionalPokedex game) =>
        GetAgreedValue(speciesId, game, ToAbilities);

    /// <inheritdoc />
    public SpeciesTrainingData? GetTrainingData(int speciesId, RegionalPokedex game) =>
        HasSpecies(speciesId, game)
            ? new SpeciesTrainingData(
                GetAgreedNumber(speciesId, game, info => info.CatchRate),
                GetAgreedValue(speciesId, game, info => new EffortValueYield(info.EV_HP, info.EV_ATK, info.EV_DEF, info.EV_SPA, info.EV_SPD, info.EV_SPE)),
                GetAgreedNumber(speciesId, game, info => info.BaseEXP),
                GetAgreedNumber(speciesId, game, info => (LevelingRate)info.EXPGrowth),
                GetAgreedNumber(speciesId, game, info => info.BaseFriendship))
            : null;

    /// <inheritdoc />
    public GenderRatio? GetGenderRatio(int speciesId, RegionalPokedex game) =>
        GetAgreedValue(speciesId, game, info => GenderRatio.FromGameValue(info.Gender));

    /// <inheritdoc />
    public SpeciesBreedingData? GetBreedingData(int speciesId, RegionalPokedex game) =>
        HasSpecies(speciesId, game)
            ? new SpeciesBreedingData(
                GetAgreedValue(speciesId, game, ToEggGroups),
                GetAgreedNumber(speciesId, game, info => info.HatchCycles * GetStepsPerEggCycle(game)))
            : null;

    /// <summary>
    /// Gets the number of steps in one egg cycle in the games that use a regional Pokédex.
    /// </summary>
    /// <param name="game">The regional Pokédex of the save's game.</param>
    /// <returns>256 in Generation III, 255 in Generation IV, and 257 in Generation V.</returns>
    internal static int GetStepsPerEggCycle(RegionalPokedex game) => game switch
    {
        RegionalPokedex.Kanto or RegionalPokedex.Hoenn => 256,
        RegionalPokedex.OriginalSinnoh or RegionalPokedex.ExtendedSinnoh or RegionalPokedex.UpdatedJohto => 255,
        RegionalPokedex.OriginalUnova or RegionalPokedex.UpdatedUnova => 257,
        _ => throw new ArgumentOutOfRangeException(nameof(game), game, "The regional Pokédex is not supported.")
    };

    /// <inheritdoc />
    public EvolutionChain? GetEvolutionChain(int speciesId, RegionalPokedex game, string languageCode)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(languageCode);
        var tables = GetTables(game);
        return tables.Length > 0
            ? PkhexEvolutionChains.Create(speciesId, game, tables.Min(table => table.MaxSpeciesID), languageCode.ToLowerInvariant())
            : null;
    }

    /// <inheritdoc />
    public SpeciesLearnset? GetLearnset(int speciesId, RegionalPokedex game, string languageCode)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(languageCode);
        var tables = GetTables(game);
        return tables.Length > 0
            ? PkhexLearnsets.Create(speciesId, game, tables.Min(table => table.MaxSpeciesID), languageCode.ToLowerInvariant())
            : null;
    }

    /// <inheritdoc />
    public IReadOnlyList<SpeciesLocation>? GetLocations(int speciesId, RegionalPokedex game, string languageCode, SaveGame? saveGame = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(languageCode);
        var tables = GetTables(game);
        return tables.Length > 0
            ? PkhexLocations.Create(speciesId, game, saveGame, tables.Min(table => table.MaxSpeciesID), languageCode.ToLowerInvariant())
            : null;
    }

    /// <inheritdoc />
    public RegionMap? GetRegionMap(RegionalPokedex game) => SchematicRegionMaps.Create(game);

    private static bool HasSpecies(int speciesId, RegionalPokedex game)
    {
        var tables = GetTables(game);
        return tables.Length > 0 && tables.All(table => speciesId > 0 && speciesId <= table.MaxSpeciesID);
    }

    private static T? GetAgreedValue<T>(int speciesId, RegionalPokedex game, Func<IPersonalInfo, T> read)
        where T : class
    {
        var values = ReadAll(speciesId, game, read);
        return values.Count > 0 && values.All(value => value.Equals(values[0])) ? values[0] : null;
    }

    private static T? GetAgreedNumber<T>(int speciesId, RegionalPokedex game, Func<IPersonalInfo, T> read)
        where T : struct
    {
        var values = ReadAll(speciesId, game, read);
        return values.Count > 0 && values.All(value => value.Equals(values[0])) ? values[0] : null;
    }

    private static List<T> ReadAll<T>(int speciesId, RegionalPokedex game, Func<IPersonalInfo, T> read) =>
        HasSpecies(speciesId, game)
            ? GetTables(game).Select(table => read(table[(ushort)speciesId])).ToList()
            : [];

    private static IPersonalTable[] GetTables(RegionalPokedex game) => game switch
    {
        RegionalPokedex.Kanto => [PersonalTable.FR, PersonalTable.LG],
        RegionalPokedex.Hoenn => [PersonalTable.RS, PersonalTable.E],
        RegionalPokedex.OriginalSinnoh => [PersonalTable.DP],
        RegionalPokedex.ExtendedSinnoh => [PersonalTable.Pt],
        RegionalPokedex.UpdatedJohto => [PersonalTable.HGSS],
        RegionalPokedex.OriginalUnova => [PersonalTable.BW],
        RegionalPokedex.UpdatedUnova => [PersonalTable.B2W2],
        _ => []
    };

    private static SpeciesAbilities ToAbilities(IPersonalInfo info)
    {
        // A species with one regular ability repeats it in both slots. Only Generation V tables have a hidden ability.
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
