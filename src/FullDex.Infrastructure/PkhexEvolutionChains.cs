using FullDex.Application;
using FullDex.Domain;
using PKHeX.Core;
using EvolutionChain = FullDex.Application.EvolutionChain;

namespace FullDex.Infrastructure;

/// <summary>
/// Builds evolution families from the evolution tables bundled with PKHeX.Core.
/// </summary>
/// <remarks>
/// Each generation has its own table, except Gold, Silver, and Crystal: the PKHeX.Core Generation II table lists
/// friendship, time-of-day, held-item, and stat evolutions as plain levels or trades, so those games read the Generation
/// III table, whose methods for the first 251 species are the same as Generation II's. A method that the save's game
/// can't perform is left out, along with the
/// species only that method reaches: Beauty in FireRed and LeafGreen, and the Mt. Coronet, Moss Rock, and Ice Rock
/// methods in HeartGold and SoulSilver. The Generation VI table lists Sliggoo's evolution as a plain level, so FullDex
/// adds the rain it needs. Each species follows the form the game shows, so Alolan Meowth evolves with friendship in Sun
/// and Moon, and an evolution into a form the game doesn't show, such as Ultra Space's regular Marowak, is left out. When
/// the save records its game, an evolution of the other game of the pair, such as Cosmoem into Lunala in a Sun save, is
/// left out too. Item and move names come from the PKHeX.Core text of the requested language, and item identifiers follow
/// the save's game, so Gold, Silver, and Crystal convert the Generation III table's items to their own numbering.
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
    /// <param name="game">The family of the save's game.</param>
    /// <param name="saveGame">The single game that created the save, or <see langword="null"/> for every game of the family.</param>
    /// <param name="maxSpeciesId">The highest species identifier the game has.</param>
    /// <param name="languageCode">The two-letter code of the language of item and move names. English is used for languages PKHeX.Core doesn't have.</param>
    /// <param name="getForm">Gets the form the game shows for a species, 0 for the regular form.</param>
    /// <returns>The family, or <see langword="null"/> when the game doesn't have the species.</returns>
    public static EvolutionChain? Create(
        int speciesId,
        GameFamily game,
        SaveGame? saveGame,
        int maxSpeciesId,
        string languageCode,
        Func<ushort, byte> getForm)
    {
        if (speciesId <= 0 || speciesId > maxSpeciesId)
        {
            return null;
        }

        var tree = GetTree(game);

        // A table can be newer than the game, such as the Generation III table that Gold, Silver, and Crystal read, so
        // pre-evolutions the game doesn't have, such as Azurill, are skipped.
        bool HasPreEvolution(ushort species) =>
            tree.Reverse.GetPreEvolutions(species, getForm(species)).Any(ancestor => ancestor.Species <= maxSpeciesId);
        var root = tree.Reverse.GetPreEvolutions((ushort)speciesId, getForm((ushort)speciesId))
            .Select(ancestor => ancestor.Species)
            .Where(ancestor => ancestor <= maxSpeciesId)
            .FirstOrDefault(ancestor => !HasPreEvolution(ancestor), (ushort)speciesId);

        var strings = GameInfo.GetStrings(languageCode);
        var itemNames = strings.GetItemStrings(GetContext(game), GetVersion(game));
        var stages = new List<EvolutionStage>();
        AddStage(root, 0, []);
        return new EvolutionChain(stages);

        void AddStage(ushort species, int depth, IReadOnlyList<EvolutionCondition> conditions)
        {
            stages.Add(new EvolutionStage(species, depth, conditions));
            var form = getForm(species);
            var evolutions = tree.Forward.GetForward(species, form).ToArray()
                .Where(method => method.Species <= maxSpeciesId && stages.All(stage => stage.SpeciesId != method.Species))
                .Where(method => IsShownForm(method, form, getForm) && IsInSaveGame(method, saveGame))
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

    private static EvolutionTree GetTree(GameFamily game) => game switch
    {
        GameFamily.RedBlue or GameFamily.Yellow => EvolutionTree.Evolves1,
        GameFamily.GoldSilver or GameFamily.Crystal or GameFamily.FireRedLeafGreen or GameFamily.RubySapphireEmerald => EvolutionTree.Evolves3,
        GameFamily.DiamondPearl or GameFamily.Platinum or GameFamily.HeartGoldSoulSilver => EvolutionTree.Evolves4,
        GameFamily.BlackWhite or GameFamily.Black2White2 => EvolutionTree.Evolves5,
        GameFamily.XY or GameFamily.OmegaRubyAlphaSapphire => EvolutionTree.Evolves6,
        GameFamily.SunMoon or GameFamily.UltraSunUltraMoon => EvolutionTree.Evolves7,
        _ => throw new ArgumentOutOfRangeException(nameof(game), game, "The game family is not supported.")
    };

    private static EntityContext GetContext(GameFamily game) => game switch
    {
        GameFamily.RedBlue or GameFamily.Yellow => EntityContext.Gen1,

        // The Generation III table numbers its items like Generation III, so their names come from that generation.
        GameFamily.GoldSilver or GameFamily.Crystal or GameFamily.FireRedLeafGreen or GameFamily.RubySapphireEmerald => EntityContext.Gen3,
        GameFamily.DiamondPearl or GameFamily.Platinum or GameFamily.HeartGoldSoulSilver => EntityContext.Gen4,
        GameFamily.BlackWhite or GameFamily.Black2White2 => EntityContext.Gen5,
        GameFamily.XY or GameFamily.OmegaRubyAlphaSapphire => EntityContext.Gen6,
        _ => EntityContext.Gen7
    };

    private static GameVersion GetVersion(GameFamily game) => game switch
    {
        GameFamily.RedBlue => GameVersion.RB,
        GameFamily.Yellow => GameVersion.YW,
        GameFamily.GoldSilver or GameFamily.Crystal => GameVersion.E,
        GameFamily.FireRedLeafGreen => GameVersion.FR,
        GameFamily.RubySapphireEmerald => GameVersion.E,
        GameFamily.DiamondPearl => GameVersion.D,
        GameFamily.Platinum => GameVersion.Pt,
        GameFamily.HeartGoldSoulSilver => GameVersion.HG,
        GameFamily.BlackWhite => GameVersion.B,
        GameFamily.Black2White2 => GameVersion.B2,
        GameFamily.XY => GameVersion.X,
        GameFamily.OmegaRubyAlphaSapphire => GameVersion.AS,
        GameFamily.SunMoon => GameVersion.SN,
        _ => GameVersion.US
    };

    // An evolution can lead to a form the game doesn't show, such as the regular Raichu that Ultra Space gives.
    private static bool IsShownForm(EvolutionMethod method, byte form, Func<ushort, byte> getForm) =>
        method.GetDestinationForm(form) == getForm(method.Species) || getForm(method.Species) == 0;

    // PKHeX.Core gives a game-specific evolution an even argument in Sun and Ultra Sun, and an odd one in Moon and Ultra Moon.
    private static bool IsInSaveGame(EvolutionMethod method, SaveGame? saveGame) =>
        method.Method is not (EvolutionType.LevelUpVersion or EvolutionType.LevelUpVersionDay or EvolutionType.LevelUpVersionNight)
        || saveGame is not (SaveGame.Sun or SaveGame.Moon or SaveGame.UltraSun or SaveGame.UltraMoon)
        || method.Argument % 2 == (saveGame is SaveGame.Sun or SaveGame.UltraSun ? 0 : 1);

    // Gold, Silver, and Crystal read the Generation III table, whose items are numbered like Generation III's. The
    // conversion goes through the Generation IV numbering, because ItemConverter.GetItemForFormat gives wrong items from
    // Generation III to II, such as 0 for the Metal Coat.
    private static int? GetSaveItemId(int tableItemId, GameFamily game)
    {
        var itemId = game is GameFamily.GoldSilver or GameFamily.Crystal
            ? ItemConverter.GetItemOld2(ItemConverter.GetItemFuture3((ushort)tableItemId))
            : tableItemId;
        return itemId > 0 ? itemId : null;
    }

    private static EvolutionCondition? ToCondition(
        EvolutionMethod method,
        ushort species,
        GameFamily game,
        IReadOnlyList<string> itemNames,
        IReadOnlyList<string> moveNames)
    {
        string? Item() => method.Argument < itemNames.Count ? itemNames[method.Argument] : null;
        EvolutionCondition WithItem(EvolutionTrigger trigger) =>
            new(trigger, ItemName: Item(), ItemId: GetSaveItemId(method.Argument, game));
        string? Move() => method.Argument < moveNames.Count ? moveNames[method.Argument] : null;
        int? Level() => method.Level > 0 ? method.Level : null;

        return method.Method switch
        {
            EvolutionType.LevelUp when species == (ushort)Species.Sliggoo => new(EvolutionTrigger.LevelInRain, Level()),
            EvolutionType.LevelUp => new(EvolutionTrigger.Level, Level()),
            EvolutionType.LevelUpFriendship => new(EvolutionTrigger.Friendship),
            EvolutionType.LevelUpFriendshipMorning => new(EvolutionTrigger.FriendshipDay),
            EvolutionType.LevelUpFriendshipNight => new(EvolutionTrigger.FriendshipNight),
            EvolutionType.Trade => new(EvolutionTrigger.Trade),
            EvolutionType.TradeHeldItem => WithItem(EvolutionTrigger.TradeHoldingItem),
            EvolutionType.TradeShelmetKarrablast => new(
                EvolutionTrigger.TradeForSpecies,
                OtherSpeciesId: TradePartners.TryGetValue(species, out var partner) ? partner : null),
            EvolutionType.UseItem => WithItem(EvolutionTrigger.UseItem),
            EvolutionType.UseItemMale => WithItem(EvolutionTrigger.UseItemMale),
            EvolutionType.UseItemFemale => WithItem(EvolutionTrigger.UseItemFemale),
            EvolutionType.LevelUpATK => new(EvolutionTrigger.LevelAttackHigher, Level()),
            EvolutionType.LevelUpAeqD => new(EvolutionTrigger.LevelAttackEqual, Level()),
            EvolutionType.LevelUpDEF => new(EvolutionTrigger.LevelDefenseHigher, Level()),
            EvolutionType.LevelUpECl5 or EvolutionType.LevelUpECgeq5 => new(EvolutionTrigger.LevelByPersonality, Level()),
            EvolutionType.LevelUpNinjask => new(EvolutionTrigger.Level, Level()),
            EvolutionType.LevelUpShedinja => new(EvolutionTrigger.LevelWithEmptySlot, Level()),
            EvolutionType.LevelUpBeauty when game != GameFamily.FireRedLeafGreen => new(EvolutionTrigger.Beauty),
            EvolutionType.LevelUpHeldItemDay => WithItem(EvolutionTrigger.LevelHoldingItemDay),
            EvolutionType.LevelUpHeldItemNight => WithItem(EvolutionTrigger.LevelHoldingItemNight),
            EvolutionType.LevelUpKnowMove => new(EvolutionTrigger.LevelKnowingMove, MoveName: Move()),
            EvolutionType.LevelUpWithTeammate => new(EvolutionTrigger.LevelWithPartySpecies, OtherSpeciesId: method.Argument),
            EvolutionType.LevelUpMale => new(EvolutionTrigger.LevelMale, Level()),
            EvolutionType.LevelUpFemale => new(EvolutionTrigger.LevelFemale, Level()),
            EvolutionType.LevelUpElectric when game != GameFamily.HeartGoldSoulSilver => new(EvolutionTrigger.LevelInMagneticField),
            EvolutionType.LevelUpForest when game != GameFamily.HeartGoldSoulSilver => new(EvolutionTrigger.LevelNearMossRock),
            EvolutionType.LevelUpCold when game != GameFamily.HeartGoldSoulSilver => new(EvolutionTrigger.LevelNearIceRock),
            EvolutionType.LevelUpFormFemale1 => new(EvolutionTrigger.LevelFemale, Level()),
            EvolutionType.LevelUpMorning => new(EvolutionTrigger.LevelDay, Level()),
            EvolutionType.LevelUpNight => new(EvolutionTrigger.LevelNight, Level()),
            EvolutionType.LevelUpAffection50MoveType when method.Argument <= (int)PokemonType.Fairy =>
                new(EvolutionTrigger.AffectionKnowingMoveType, MoveType: (PokemonType)method.Argument),
            // PKHeX.Core names Pancham's method after a move type, but the game checks for a Dark-type party member.
            EvolutionType.LevelUpMoveType => new(EvolutionTrigger.LevelWithDarkTypeInParty, Level()),
            EvolutionType.LevelUpInverted => new(EvolutionTrigger.LevelUpsideDown, Level()),
            EvolutionType.LevelUpWeather => new(EvolutionTrigger.LevelInRain, Level()),
            EvolutionType.LevelUpVersion => new(EvolutionTrigger.Level, Level()),
            EvolutionType.LevelUpVersionDay => new(EvolutionTrigger.LevelDay, Level()),
            EvolutionType.LevelUpVersionNight => new(EvolutionTrigger.LevelNight, Level()),
            EvolutionType.LevelUpSummit => new(EvolutionTrigger.LevelAtMountLanakila),
            _ => null
        };
    }
}
