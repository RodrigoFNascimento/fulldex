using FullDex.Application;
using FullDex.Domain;
using PKHeX.Core;
using EvolutionChain = FullDex.Application.EvolutionChain;

namespace FullDex.Infrastructure;

/// <summary>
/// Builds evolution families from the evolution tables bundled with PKHeX.Core.
/// </summary>
/// <remarks>
/// Each generation has its own table. A method that the save's game can't perform is left out, along with the
/// species only that method reaches: Beauty in FireRed and LeafGreen, and the Mt. Coronet, Moss Rock, and Ice Rock
/// methods in HeartGold and SoulSilver. Item and move names come from the PKHeX.Core text of the requested language.
/// </remarks>
internal static class PkhexEvolutionChains
{
    private static readonly Dictionary<ushort, ushort> TradePartners = new()
    {
        [(ushort)Species.Karrablast] = (ushort)Species.Shelmet,
        [(ushort)Species.Shelmet] = (ushort)Species.Karrablast
    };

    /// <summary>
    /// Creates the evolution family of a species as the save's game defines it.
    /// </summary>
    /// <param name="speciesId">The stable national species identifier.</param>
    /// <param name="game">The regional Pokédex of the save's game.</param>
    /// <param name="maxSpeciesId">The highest species identifier the game has.</param>
    /// <param name="languageCode">The two-letter code of the language of item and move names. English is used for languages PKHeX.Core doesn't have.</param>
    /// <returns>The family, or <see langword="null"/> when the game doesn't have the species.</returns>
    public static EvolutionChain? Create(int speciesId, RegionalPokedex game, int maxSpeciesId, string languageCode)
    {
        if (speciesId <= 0 || speciesId > maxSpeciesId)
        {
            return null;
        }

        var tree = GetTree(game);
        var root = tree.Reverse.GetPreEvolutions((ushort)speciesId, 0)
            .Select(ancestor => ancestor.Species)
            .FirstOrDefault(ancestor => !tree.Reverse.GetPreEvolutions(ancestor, 0).Any(), (ushort)speciesId);

        var strings = GameInfo.GetStrings(languageCode);
        var itemNames = strings.GetItemStrings(GetContext(game), GetVersion(game));
        var stages = new List<EvolutionStage>();
        AddStage(root, 0, []);
        return new EvolutionChain(stages);

        void AddStage(ushort species, int depth, IReadOnlyList<EvolutionCondition> conditions)
        {
            stages.Add(new EvolutionStage(species, depth, conditions));
            var evolutions = tree.Forward.GetForward(species, 0).ToArray()
                .Where(method => method.Species <= maxSpeciesId && stages.All(stage => stage.SpeciesId != method.Species))
                .Select(method => (method.Species, Condition: ToCondition(method, species, game, itemNames, strings.movelist)))
                .Where(evolution => evolution.Condition is not null)
                .GroupBy(evolution => evolution.Species)
                .OrderBy(group => group.Key);
            foreach (var evolution in evolutions)
            {
                AddStage(evolution.Key, depth + 1, evolution.Select(item => item.Condition!).Distinct().ToArray());
            }
        }
    }

    private static EvolutionTree GetTree(RegionalPokedex game) => game switch
    {
        RegionalPokedex.Kanto or RegionalPokedex.Hoenn => EvolutionTree.Evolves3,
        RegionalPokedex.OriginalSinnoh or RegionalPokedex.ExtendedSinnoh or RegionalPokedex.UpdatedJohto => EvolutionTree.Evolves4,
        RegionalPokedex.OriginalUnova or RegionalPokedex.UpdatedUnova => EvolutionTree.Evolves5,
        _ => throw new ArgumentOutOfRangeException(nameof(game), game, "The regional Pokédex is not supported.")
    };

    private static EntityContext GetContext(RegionalPokedex game) => game switch
    {
        RegionalPokedex.Kanto or RegionalPokedex.Hoenn => EntityContext.Gen3,
        RegionalPokedex.OriginalSinnoh or RegionalPokedex.ExtendedSinnoh or RegionalPokedex.UpdatedJohto => EntityContext.Gen4,
        _ => EntityContext.Gen5
    };

    private static GameVersion GetVersion(RegionalPokedex game) => game switch
    {
        RegionalPokedex.Kanto => GameVersion.FR,
        RegionalPokedex.Hoenn => GameVersion.E,
        RegionalPokedex.OriginalSinnoh => GameVersion.D,
        RegionalPokedex.ExtendedSinnoh => GameVersion.Pt,
        RegionalPokedex.UpdatedJohto => GameVersion.HG,
        RegionalPokedex.OriginalUnova => GameVersion.B,
        _ => GameVersion.B2
    };

    private static EvolutionCondition? ToCondition(
        EvolutionMethod method,
        ushort species,
        RegionalPokedex game,
        IReadOnlyList<string> itemNames,
        IReadOnlyList<string> moveNames)
    {
        string? Item() => method.Argument < itemNames.Count ? itemNames[method.Argument] : null;
        string? Move() => method.Argument < moveNames.Count ? moveNames[method.Argument] : null;
        int? Level() => method.Level > 0 ? method.Level : null;

        return method.Method switch
        {
            EvolutionType.LevelUp => new(EvolutionTrigger.Level, Level()),
            EvolutionType.LevelUpFriendship => new(EvolutionTrigger.Friendship),
            EvolutionType.LevelUpFriendshipMorning => new(EvolutionTrigger.FriendshipDay),
            EvolutionType.LevelUpFriendshipNight => new(EvolutionTrigger.FriendshipNight),
            EvolutionType.Trade => new(EvolutionTrigger.Trade),
            EvolutionType.TradeHeldItem => new(EvolutionTrigger.TradeHoldingItem, ItemName: Item()),
            EvolutionType.TradeShelmetKarrablast => new(
                EvolutionTrigger.TradeForSpecies,
                OtherSpeciesId: TradePartners.TryGetValue(species, out var partner) ? partner : null),
            EvolutionType.UseItem => new(EvolutionTrigger.UseItem, ItemName: Item()),
            EvolutionType.UseItemMale => new(EvolutionTrigger.UseItemMale, ItemName: Item()),
            EvolutionType.UseItemFemale => new(EvolutionTrigger.UseItemFemale, ItemName: Item()),
            EvolutionType.LevelUpATK => new(EvolutionTrigger.LevelAttackHigher, Level()),
            EvolutionType.LevelUpAeqD => new(EvolutionTrigger.LevelAttackEqual, Level()),
            EvolutionType.LevelUpDEF => new(EvolutionTrigger.LevelDefenseHigher, Level()),
            EvolutionType.LevelUpECl5 or EvolutionType.LevelUpECgeq5 => new(EvolutionTrigger.LevelByPersonality, Level()),
            EvolutionType.LevelUpNinjask => new(EvolutionTrigger.Level, Level()),
            EvolutionType.LevelUpShedinja => new(EvolutionTrigger.LevelWithEmptySlot, Level()),
            EvolutionType.LevelUpBeauty when game != RegionalPokedex.Kanto => new(EvolutionTrigger.Beauty),
            EvolutionType.LevelUpHeldItemDay => new(EvolutionTrigger.LevelHoldingItemDay, ItemName: Item()),
            EvolutionType.LevelUpHeldItemNight => new(EvolutionTrigger.LevelHoldingItemNight, ItemName: Item()),
            EvolutionType.LevelUpKnowMove => new(EvolutionTrigger.LevelKnowingMove, MoveName: Move()),
            EvolutionType.LevelUpWithTeammate => new(EvolutionTrigger.LevelWithPartySpecies, OtherSpeciesId: method.Argument),
            EvolutionType.LevelUpMale => new(EvolutionTrigger.LevelMale, Level()),
            EvolutionType.LevelUpFemale => new(EvolutionTrigger.LevelFemale, Level()),
            EvolutionType.LevelUpElectric when game != RegionalPokedex.UpdatedJohto => new(EvolutionTrigger.LevelInMagneticField),
            EvolutionType.LevelUpForest when game != RegionalPokedex.UpdatedJohto => new(EvolutionTrigger.LevelNearMossRock),
            EvolutionType.LevelUpCold when game != RegionalPokedex.UpdatedJohto => new(EvolutionTrigger.LevelNearIceRock),
            _ => null
        };
    }
}
