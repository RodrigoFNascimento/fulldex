using FullDex.Application;
using FullDex.Desktop.Resources;
using FullDex.Domain;

namespace FullDex.Desktop;

/// <summary>
/// Describes the attacking types that deal one damage multiplier to the selected species.
/// </summary>
/// <param name="MultiplierText">The multiplier as the tab shows it, for example <c>×½</c>.</param>
/// <param name="MultiplierName">The multiplier in words, which assistive technologies announce.</param>
/// <param name="Types">The attacking types, in type order.</param>
internal sealed record TypeEffectivenessGroup(string MultiplierText, string MultiplierName, IReadOnlyList<PokemonTypeBadge> Types)
{
    /// <summary>
    /// Gets the multiplier and types that assistive technologies announce for the group.
    /// </summary>
    public string AccessibleName => $"{MultiplierName}: {string.Join(", ", Types.Select(type => type.Label))}";
}

/// <summary>
/// Describes the type effectiveness against the selected species shown in the Stats tab.
/// </summary>
internal sealed class SpeciesTypeEffectivenessViewModel
{
    private static readonly (double Multiplier, string Text, Func<string> Name)[] ShownMultipliers =
    [
        (4, "×4", () => UiText.QuadrupleDamage),
        (2, "×2", () => UiText.DoubleDamage),
        (0.5, "×½", () => UiText.HalfDamage),
        (0.25, "×¼", () => UiText.QuarterDamage),
        (0, "×0", () => UiText.NoDamage)
    ];

    private SpeciesTypeEffectivenessViewModel(IReadOnlyList<TypeEffectivenessGroup> groups)
    {
        Groups = groups;
    }

    /// <summary>
    /// Gets the groups of attacking types that don't deal regular damage, from most to least damage.
    /// </summary>
    /// <remarks>
    /// A multiplier that no attacking type has isn't listed.
    /// </remarks>
    public IReadOnlyList<TypeEffectivenessGroup> Groups { get; }

    /// <summary>
    /// Creates the type effectiveness content for a species' types in the save's game.
    /// </summary>
    /// <param name="types">The species' types in the save's game.</param>
    /// <param name="game">The regional Pokédex of the save's game, which selects the type chart.</param>
    /// <returns>The type effectiveness content.</returns>
    public static SpeciesTypeEffectivenessViewModel FromTypes(SpeciesTypes types, RegionalPokedex game)
    {
        ArgumentNullException.ThrowIfNull(types);

        var matchups = TypeChart.ForGame(game).GetMatchupsAgainst(types.All);
        return new(
            ShownMultipliers
                .Select(shown => new TypeEffectivenessGroup(
                    shown.Text,
                    shown.Name(),
                    matchups
                        .Where(matchup => matchup.Multiplier == shown.Multiplier)
                        .Select(matchup => new PokemonTypeBadge(matchup.AttackingType))
                        .ToArray()))
                .Where(group => group.Types.Count > 0)
                .ToArray());
    }
}
