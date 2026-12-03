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
/// Identifies a completion goal of the Planner screen, which chooses the species the Planner lists.
/// </summary>
internal enum SpeciesGoal
{
    /// <summary>Species not caught yet whose previous evolution stage the player owns.</summary>
    ReadyToEvolve,

    /// <summary>First-stage species not caught yet that a Pokémon the player owns can hatch.</summary>
    ReadyToBreed,

    /// <summary>Species a Pokédex completion reward still needs.</summary>
    Reward,

    /// <summary>Species not caught yet that the save's game has, in the wild, by evolving, or otherwise.</summary>
    Obtainable,

    /// <summary>Species not caught yet that come only from another game or an event.</summary>
    Elsewhere,

    /// <summary>Species not caught yet that are found in one place of the save's game.</summary>
    Place,

    /// <summary>Species not caught yet with a wild encounter that happens at the computer's current time and season.</summary>
    CatchableNow,

    /// <summary>Species not caught yet in All my games that one of the player's games can get.</summary>
    InMyGames
}

/// <summary>
/// Identifies the group a completion goal is listed in on the Planner screen.
/// </summary>
internal enum SpeciesGoalGroup
{
    /// <summary>Where to catch the missing species: Catchable now and Missing by place.</summary>
    WhereToCatch,

    /// <summary>How to get the missing species: Ready to evolve, Ready to breed, Obtainable in this save, From other games or events, and In my games.</summary>
    HowToGet,

    /// <summary>The Pokédex rewards of the current view, such as the diploma and the Shiny Charm.</summary>
    Rewards
}

/// <summary>
/// Describes one completion goal of the Planner screen.
/// </summary>
/// <param name="Goal">The kind of goal.</param>
/// <param name="Reward">The reward, for <see cref="SpeciesGoal.Reward"/>; otherwise <see langword="null"/>.</param>
/// <param name="Label">The localized label, which includes the goal's progress and which assistive technologies announce.</param>
/// <param name="Name">The localized name of the goal, for example "Ready to evolve" or "Diploma".</param>
/// <param name="Count">The goal's count or progress shown after its name, for example "12", "140/150 caught", or "…" while it loads.</param>
/// <param name="Done">The species a reward counts so far; 0 for other goals.</param>
/// <param name="Required">The species a reward needs; 0 for other goals, which have no progress bar.</param>
internal sealed record SpeciesGoalOption(
    SpeciesGoal Goal,
    PokedexReward? Reward,
    string Label,
    string Name,
    string Count,
    int Done = 0,
    int Required = 0)
{
    /// <summary>
    /// Gets the group the goal is listed in.
    /// </summary>
    public SpeciesGoalGroup Group => Goal switch
    {
        SpeciesGoal.CatchableNow or SpeciesGoal.Place => SpeciesGoalGroup.WhereToCatch,
        SpeciesGoal.Reward => SpeciesGoalGroup.Rewards,
        _ => SpeciesGoalGroup.HowToGet
    };

    /// <summary>
    /// Gets a value indicating whether the goal shows a segmented progress bar, as the rewards do.
    /// </summary>
    public bool HasProgressBar => Required > 0;

    /// <summary>
    /// Returns a value indicating whether two options stand for the same goal, whatever their progress.
    /// </summary>
    /// <param name="other">The other option.</param>
    /// <returns><see langword="true"/> when both options stand for the same goal.</returns>
    public bool IsSameGoal(SpeciesGoalOption? other) =>
        other is not null && other.Goal == Goal && ReferenceEquals(other.Reward, Reward);

    /// <summary>
    /// Returns the label, which assistive technologies announce for the option.
    /// </summary>
    /// <returns>The localized label.</returns>
    public override string ToString() => Label;
}
