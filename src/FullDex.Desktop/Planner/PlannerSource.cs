using FullDex.Application;
using FullDex.Domain;

namespace FullDex.Desktop;

/// <summary>
/// Holds what the Planner plans for: the shown save or saves, the current Pokédex view, and the display options.
/// </summary>
/// <param name="Species">The rows of every species the save tracks.</param>
/// <param name="ViewSpecies">The rows of the current Pokédex view, in its order.</param>
/// <param name="Save">The open save, or <see langword="null"/> when none is open.</param>
/// <param name="ShownGames">The combined saves while All my games is shown; otherwise, <see langword="null"/>.</param>
/// <param name="Pokedex">The regional Pokédex of the current view, or <see langword="null"/> for the National Pokédex.</param>
/// <param name="GameIndex">The species index of the open save's game, or <see langword="null"/> until it's built.</param>
/// <param name="ShowAllSpeciesData">Whether species that aren't caught show their data.</param>
internal sealed record PlannerSource(
    IReadOnlyList<SpeciesStateViewModel> Species,
    IReadOnlyList<SpeciesStateViewModel> ViewSpecies,
    LoadedSave? Save,
    SaveCollection? ShownGames,
    RegionalPokedex? Pokedex,
    SpeciesGameIndex? GameIndex,
    bool ShowAllSpeciesData)
{
    /// <summary>
    /// Gets the source before a save is open.
    /// </summary>
    public static PlannerSource Empty { get; } = new([], [], null, null, null, null, false);
}
