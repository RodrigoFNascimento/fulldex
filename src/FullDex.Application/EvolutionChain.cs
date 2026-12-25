using FullDex.Domain;

namespace FullDex.Application;

/// <summary>
/// Contains the evolution family of a species in one game, from the first stage to the last.
/// </summary>
/// <param name="Stages">
/// The stages in display order: each stage is followed by the stages it evolves into, so a branching family such as
/// Eevee's lists every branch under its parent.
/// </param>
public sealed record EvolutionChain(IReadOnlyList<EvolutionStage> Stages)
{
    /// <summary>
    /// Finds the stage a species evolves from.
    /// </summary>
    /// <param name="speciesId">The stable national species identifier of a stage of the family.</param>
    /// <returns>
    /// The nearest earlier stage one evolution closer to the first stage, or <see langword="null"/> for the first stage
    /// or a species that isn't in the family.
    /// </returns>
    public EvolutionStage? FindParent(int speciesId)
    {
        var index = Stages.ToList().FindIndex(stage => stage.SpeciesId == speciesId);
        if (index < 0)
        {
            return null;
        }

        var depth = Stages[index].Depth;
        for (var previous = index - 1; previous >= 0; previous--)
        {
            if (Stages[previous].Depth == depth - 1)
            {
                return Stages[previous];
            }
        }

        return null;
    }
}

/// <summary>
/// Describes one species of an evolution family.
/// </summary>
/// <param name="SpeciesId">The stable national species identifier.</param>
/// <param name="Depth">The number of evolutions from the first stage, which is 0.</param>
/// <param name="Conditions">The ways the previous stage evolves into this one, empty for the first stage.</param>
public sealed record EvolutionStage(int SpeciesId, int Depth, IReadOnlyList<EvolutionCondition> Conditions);

/// <summary>
/// Describes one way a species evolves.
/// </summary>
/// <param name="Trigger">What makes the species evolve.</param>
/// <param name="Level">The minimum level, or <see langword="null"/> when the trigger has none.</param>
/// <param name="ItemName">The localized name of the item used or held, or <see langword="null"/>.</param>
/// <param name="MoveName">The localized name of the move the species must know, or <see langword="null"/>.</param>
/// <param name="OtherSpeciesId">The species that must be in the party or traded for, or <see langword="null"/>.</param>
/// <param name="MoveType">The type of the move the species must know, or <see langword="null"/>.</param>
/// <param name="ItemId">
/// The item used or held, in the item numbering of the save's game, so that it matches the save's bag and held items, or
/// <see langword="null"/>.
/// </param>
public sealed record EvolutionCondition(
    EvolutionTrigger Trigger,
    int? Level = null,
    string? ItemName = null,
    string? MoveName = null,
    int? OtherSpeciesId = null,
    PokemonType? MoveType = null,
    int? ItemId = null);

/// <summary>
/// Identifies what makes a species evolve in Generation III to VII games.
/// </summary>
public enum EvolutionTrigger
{
    /// <summary>
    /// Reaching a level.
    /// </summary>
    Level,

    /// <summary>
    /// Leveling up with high friendship.
    /// </summary>
    Friendship,

    /// <summary>
    /// Leveling up with high friendship during the day.
    /// </summary>
    FriendshipDay,

    /// <summary>
    /// Leveling up with high friendship at night.
    /// </summary>
    FriendshipNight,

    /// <summary>
    /// Being traded.
    /// </summary>
    Trade,

    /// <summary>
    /// Being traded while holding an item.
    /// </summary>
    TradeHoldingItem,

    /// <summary>
    /// Being traded for a specific species.
    /// </summary>
    TradeForSpecies,

    /// <summary>
    /// Using an item on the species.
    /// </summary>
    UseItem,

    /// <summary>
    /// Using an item on a male of the species.
    /// </summary>
    UseItemMale,

    /// <summary>
    /// Using an item on a female of the species.
    /// </summary>
    UseItemFemale,

    /// <summary>
    /// Reaching a level with Attack higher than Defense.
    /// </summary>
    LevelAttackHigher,

    /// <summary>
    /// Reaching a level with Attack equal to Defense.
    /// </summary>
    LevelAttackEqual,

    /// <summary>
    /// Reaching a level with Defense higher than Attack.
    /// </summary>
    LevelDefenseHigher,

    /// <summary>
    /// Reaching a level, with the result set by the species' personality value.
    /// </summary>
    LevelByPersonality,

    /// <summary>
    /// Reaching a level with an empty party slot and a spare Poké Ball, which adds this species to the party.
    /// </summary>
    LevelWithEmptySlot,

    /// <summary>
    /// Leveling up with high Beauty.
    /// </summary>
    Beauty,

    /// <summary>
    /// Leveling up while holding an item during the day.
    /// </summary>
    LevelHoldingItemDay,

    /// <summary>
    /// Leveling up while holding an item at night.
    /// </summary>
    LevelHoldingItemNight,

    /// <summary>
    /// Leveling up while knowing a move.
    /// </summary>
    LevelKnowingMove,

    /// <summary>
    /// Leveling up with a specific species in the party.
    /// </summary>
    LevelWithPartySpecies,

    /// <summary>
    /// Reaching a level as a male.
    /// </summary>
    LevelMale,

    /// <summary>
    /// Reaching a level as a female.
    /// </summary>
    LevelFemale,

    /// <summary>
    /// Leveling up in a special magnetic field.
    /// </summary>
    LevelInMagneticField,

    /// <summary>
    /// Leveling up near a Moss Rock.
    /// </summary>
    LevelNearMossRock,

    /// <summary>
    /// Leveling up near an Ice Rock.
    /// </summary>
    LevelNearIceRock,

    /// <summary>
    /// Reaching a level during the day.
    /// </summary>
    LevelDay,

    /// <summary>
    /// Reaching a level at night.
    /// </summary>
    LevelNight,

    /// <summary>
    /// Leveling up with high affection while knowing a move of a type.
    /// </summary>
    AffectionKnowingMoveType,

    /// <summary>
    /// Reaching a level with a Dark-type Pokémon in the party.
    /// </summary>
    LevelWithDarkTypeInParty,

    /// <summary>
    /// Reaching a level while holding the console upside down.
    /// </summary>
    LevelUpsideDown,

    /// <summary>
    /// Reaching a level while it rains in the overworld.
    /// </summary>
    LevelInRain,

    /// <summary>
    /// Leveling up at Mount Lanakila.
    /// </summary>
    LevelAtMountLanakila
}
