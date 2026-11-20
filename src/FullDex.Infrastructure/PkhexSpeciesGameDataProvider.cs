using FullDex.Application;
using FullDex.Domain;
using PKHeX.Core;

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

    private static T? GetAgreedValue<T>(int speciesId, RegionalPokedex game, Func<IPersonalInfo, T> read)
        where T : class
    {
        T? result = null;
        foreach (var table in GetTables(game))
        {
            if (speciesId <= 0 || speciesId > table.MaxSpeciesID)
            {
                return null;
            }

            var value = read(table[(ushort)speciesId]);
            if (result is not null && !result.Equals(value))
            {
                return null;
            }

            result = value;
        }

        return result;
    }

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

    private static SpeciesTypes ToTypes(IPersonalInfo info)
    {
        // PKHeX.Core numbers types in the games' order, which PokemonType follows. A single-type species repeats its type.
        var primary = (PokemonType)info.Type1;
        var secondary = (PokemonType)info.Type2;
        return new SpeciesTypes(primary, secondary == primary ? null : secondary);
    }
}
