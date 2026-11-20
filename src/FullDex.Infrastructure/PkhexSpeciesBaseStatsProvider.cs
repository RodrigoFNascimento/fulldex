using FullDex.Application;
using FullDex.Domain;
using PKHeX.Core;

namespace FullDex.Infrastructure;

/// <summary>
/// Reads per-game base stats from the personal tables bundled with PKHeX.Core.
/// </summary>
/// <remarks>
/// A regional Pokédex can be shared by games whose tables differ, such as Deoxys in FireRed and LeafGreen. The save
/// doesn't say which of those games created it, so the stats are left out when the tables disagree.
/// </remarks>
public sealed class PkhexSpeciesBaseStatsProvider : ISpeciesBaseStatsProvider
{
    /// <inheritdoc />
    public SpeciesBaseStats? GetBaseStats(int speciesId, RegionalPokedex game)
    {
        SpeciesBaseStats? result = null;
        foreach (var table in GetTables(game))
        {
            if (speciesId <= 0 || speciesId > table.MaxSpeciesID)
            {
                return null;
            }

            var stats = ToBaseStats(table[(ushort)speciesId]);
            if (result is not null && result != stats)
            {
                return null;
            }

            result = stats;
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

    private static SpeciesBaseStats ToBaseStats(IBaseStat stats) => new(
        stats.HP,
        stats.ATK,
        stats.DEF,
        stats.SPA,
        stats.SPD,
        stats.SPE);
}
