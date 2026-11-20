using FullDex.Domain;

namespace FullDex.Application;

/// <summary>
/// Contains the catching and training values of a species in one game.
/// </summary>
/// <param name="CatchRate">The catch rate from 3 to 255, where higher values are easier to catch.</param>
/// <param name="EffortValueYield">The effort values a defeated species gives.</param>
/// <param name="BaseExperience">The base experience a defeated species gives.</param>
/// <param name="LevelingRate">How much experience the species needs to reach each level.</param>
/// <param name="BaseFriendship">The friendship of a newly caught species.</param>
/// <remarks>
/// A value is <see langword="null"/> when the games that share the save's regional Pokédex disagree on it.
/// </remarks>
public sealed record SpeciesTrainingData(
    int? CatchRate,
    EffortValueYield? EffortValueYield,
    int? BaseExperience,
    LevelingRate? LevelingRate,
    int? BaseFriendship);

/// <summary>
/// Contains the effort values a defeated species gives for each stat.
/// </summary>
/// <param name="HitPoints">The HP effort values.</param>
/// <param name="Attack">The Attack effort values.</param>
/// <param name="Defense">The Defense effort values.</param>
/// <param name="SpecialAttack">The Special Attack effort values.</param>
/// <param name="SpecialDefense">The Special Defense effort values.</param>
/// <param name="Speed">The Speed effort values.</param>
public sealed record EffortValueYield(
    int HitPoints,
    int Attack,
    int Defense,
    int SpecialAttack,
    int SpecialDefense,
    int Speed);
