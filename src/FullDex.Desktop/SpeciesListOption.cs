using FullDex.Domain;

namespace FullDex.Desktop;

/// <summary>
/// Pairs a value of a species list filter or sort order with its localized label.
/// </summary>
/// <typeparam name="T">The type of the value.</typeparam>
/// <param name="Value">The value applied when the option is selected.</param>
/// <param name="Label">The localized label shown for the option.</param>
internal sealed record SpeciesListOption<T>(T Value, string Label)
{
    /// <summary>
    /// Returns the label, which the drop-down shows and assistive technologies announce for the option.
    /// </summary>
    /// <returns>The localized label.</returns>
    public override string ToString() => Label;
}

/// <summary>
/// Identifies a filter that the list toolbar adds as a removable chip.
/// </summary>
internal enum SpeciesFilterChip
{
    /// <summary>The type the listed species must have.</summary>
    Type,

    /// <summary>The generation that introduced the listed species.</summary>
    Generation,

    /// <summary>The move the listed species must learn.</summary>
    Move,

    /// <summary>The ability the listed species must be able to have.</summary>
    Ability
}

/// <summary>
/// Identifies the order of the species list.
/// </summary>
internal enum SpeciesSortOrder
{
    /// <summary>The order of the Pokédex being shown.</summary>
    Number,

    /// <summary>Grouped by primary type, then by secondary type, in type order.</summary>
    Type,

    /// <summary>Grouped by the generation that introduced each species.</summary>
    Generation
}

/// <summary>
/// Identifies which completion goal limits the species list.
/// </summary>
internal enum SpeciesGoal
{
    /// <summary>No goal limits the list.</summary>
    None,

    /// <summary>Species not caught yet whose previous evolution stage is caught.</summary>
    ReadyToEvolve,

    /// <summary>Species a Pokédex completion reward still needs.</summary>
    Reward,

    /// <summary>Species not caught yet that the save's game has, in the wild, by evolving, or otherwise.</summary>
    Obtainable,

    /// <summary>Species not caught yet that come only from another game or an event.</summary>
    Elsewhere,

    /// <summary>Species not caught yet that are found in one place of the save's game.</summary>
    Place,

    /// <summary>Species not caught yet with a wild encounter that happens at the computer's current time and season.</summary>
    CatchableNow
}

/// <summary>
/// Describes one completion goal offered above the species list.
/// </summary>
/// <param name="Goal">The kind of goal.</param>
/// <param name="Reward">The reward, for <see cref="SpeciesGoal.Reward"/>; otherwise <see langword="null"/>.</param>
/// <param name="Label">The localized label, which includes the goal's progress.</param>
internal sealed record SpeciesGoalOption(SpeciesGoal Goal, PokedexReward? Reward, string Label)
{
    /// <summary>
    /// Returns a value indicating whether two options stand for the same goal, whatever their progress.
    /// </summary>
    /// <param name="other">The other option.</param>
    /// <returns><see langword="true"/> when both options stand for the same goal.</returns>
    public bool IsSameGoal(SpeciesGoalOption? other) =>
        other is not null && other.Goal == Goal && ReferenceEquals(other.Reward, Reward);

    /// <summary>
    /// Returns the label, which the drop-down shows and assistive technologies announce for the option.
    /// </summary>
    /// <returns>The localized label.</returns>
    public override string ToString() => Label;
}
