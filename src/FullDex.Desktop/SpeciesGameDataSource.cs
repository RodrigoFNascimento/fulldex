using FullDex.Application;
using FullDex.Domain;

namespace FullDex.Desktop;

/// <summary>
/// Identifies where the detail tabs read the reference data of the selected species.
/// </summary>
/// <param name="Provider">The provider of per-game species reference data.</param>
/// <param name="SpeciesId">The selected species.</param>
/// <param name="Game">The save's game.</param>
internal readonly record struct SpeciesGameDataSource(ISpeciesGameDataProvider Provider, int SpeciesId, RegionalPokedex Game);
