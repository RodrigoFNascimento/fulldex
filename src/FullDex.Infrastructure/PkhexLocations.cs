using FullDex.Application;
using FullDex.Domain;
using PKHeX.Core;

namespace FullDex.Infrastructure;

/// <summary>
/// Lists where a species is found in a game from the encounter tables bundled with PKHeX.Core.
/// </summary>
/// <remarks>
/// Only the species' own wild encounters, one-time encounters and gifts, and in-game trades of the save's games are
/// listed. Eggs, pre-evolutions, event distributions, and other games such as Pokémon Colosseum, the Pokéwalker, and the
/// Entree Forest are left out, and so is the Friend Safari, whose Pokémon depend on the player's friends. The Sun and
/// Moon tables don't tell walking, surfing, and fishing apart, so those slots are wild encounters. Red, Blue, and Yellow
/// encounters use the FireRed and LeafGreen location numbers, and their gifts, one-time encounters, and trades get their
/// place from <see cref="GenerationOneLocations"/>. Gold, Silver, and Crystal trades and roaming Pokémon get their place
/// from <see cref="GenerationTwoLocations"/>, and the Headbutt trees whose rarer Pokémon depend on the player's Trainer
/// ID are left out. Area and game names come from the PKHeX.Core text of the requested
/// language.
/// </remarks>
internal static class PkhexLocations
{
    // An X and Y area keeps the game's slot table: 60 walking slots in grass, flowers, and rough terrain, then 5 surfing,
    // 5 Rock Smash, and 3 slots for each rod. A few areas add walking slots after the table for random forms.
    private const int XYSurfSlot = 60;
    private const int XYRockSmashSlot = 65;
    private const int XYOldRodSlot = 70;
    private const int XYGoodRodSlot = 73;
    private const int XYSuperRodSlot = 76;
    private const int XYTableLength = 79;

    // The Ultra Space areas that Ultra Wormholes lead to. Ultra Megalopolis isn't one of them.
    private static readonly HashSet<ushort> UltraSpaceLocations = [190, 210, 212, 214, 216, 218, 220, 222];

    // An Omega Ruby and Alpha Sapphire area keeps the game's slot table: 24 walking slots in grass and tall grass, 3 slots
    // of hidden Pokémon that only the DexNav finds, then 5 surfing and 3 slots for each rod. Rock Smash has its own area.
    private const int OmegaRubyAlphaSapphireDexNavSlot = 24;
    private const int OmegaRubyAlphaSapphireSurfSlot = 27;
    private const int OmegaRubyAlphaSapphireOldRodSlot = 32;
    private const int OmegaRubyAlphaSapphireGoodRodSlot = 35;
    private const int OmegaRubyAlphaSapphireSuperRodSlot = 38;

    /// <summary>
    /// Lists the areas and encounter methods of a species in the save's game.
    /// </summary>
    /// <param name="speciesId">The stable national species identifier.</param>
    /// <param name="form">The form whose encounters are wanted, 0 for the regular form.</param>
    /// <param name="game">The family of the save's game.</param>
    /// <param name="saveGame">The single game that created the save, or <see langword="null"/> for every game of the family.</param>
    /// <param name="maxSpeciesId">The highest species identifier the game has.</param>
    /// <param name="languageCode">The two-letter code of the language of area and game names. English is used for languages PKHeX.Core doesn't have.</param>
    /// <returns>The locations in table order, or <see langword="null"/> when the game doesn't have the species.</returns>
    public static IReadOnlyList<SpeciesLocation>? Create(
        int speciesId,
        byte form,
        GameFamily game,
        SaveGame? saveGame,
        int maxSpeciesId,
        string languageCode)
    {
        if (speciesId <= 0 || speciesId > maxSpeciesId)
        {
            return null;
        }

        var strings = GameInfo.GetStrings(languageCode);
        var versions = GetVersions(game, saveGame);
        var generation = GetGeneration(game);
        var found = new List<(ushort Location, EncounterMethod Method, int LevelMin, int LevelMax, GameVersion Version)>();
        foreach (var version in versions)
        {
            var entity = CreateEntity(generation, (ushort)speciesId, form);
            foreach (var encounter in EncounterMovesetGenerator.GenerateEncounters(entity, ReadOnlyMemory<ushort>.Empty, version))
            {
                if (encounter.Species == speciesId
                    && !encounter.IsEgg
                    && encounter.Version.Contains(version)
                    && encounter is ILocation location
                    && GetMethod(encounter) is { } method)
                {
                    var places = generation switch
                    {
                        1 when location.Location == 0 => GenerationOneLocations.Get(encounter, version),
                        2 => GenerationTwoLocations.Get(encounter) ?? [location.Location],
                        _ => [location.Location]
                    };
                    found.AddRange(places.Select(place => (place, method, (int)encounter.LevelMin, (int)encounter.LevelMax, version)));
                }
            }
        }

        return found
            .GroupBy(item => (item.Location, item.Method))
            .Select(group =>
            {
                var groupVersions = group.Select(item => item.Version).Distinct().ToArray();
                return new SpeciesLocation(
                    strings.GetLocationName(false, group.Key.Location, generation, generation, groupVersions[0]),
                    group.Key.Method,
                    group.Min(item => item.LevelMin),
                    group.Max(item => item.LevelMax),
                    groupVersions.Length == versions.Length
                        ? []
                        : versions.Where(groupVersions.Contains).Select(version => GetGameName(strings, version)).ToArray(),
                    group.Key.Location,
                    groupVersions.Length == versions.Length ? [] : versions.Where(groupVersions.Contains).Select(ToSaveGame).ToArray());
            })
            .ToArray();
    }

    /// <summary>
    /// Returns a value indicating whether a Mystery Gift or another event distribution of a species that PKHeX.Core
    /// bundles can be received in the save's game.
    /// </summary>
    /// <remarks>
    /// PKHeX.Core 26.12.2 bundles the Mew events of Red, Blue, and Yellow, no Gold, Silver, or Crystal events, and the
    /// event distributions of Generations III to VII. It knows which Generation V games could receive each
    /// Generation V event.
    /// </remarks>
    /// <param name="speciesId">The stable national species identifier.</param>
    /// <param name="form">The form whose events are wanted, 0 for the regular form.</param>
    /// <param name="game">The family of the save's game.</param>
    /// <param name="saveGame">The single game that created the save, or <see langword="null"/> for every game of the family.</param>
    /// <param name="maxSpeciesId">The highest species identifier the game has.</param>
    /// <returns><see langword="true"/> when an event distributes the species to the game.</returns>
    public static bool HasEvent(int speciesId, byte form, GameFamily game, SaveGame? saveGame, int maxSpeciesId)
    {
        if (speciesId <= 0 || speciesId > maxSpeciesId)
        {
            return false;
        }

        var generation = GetGeneration(game);
        return GetVersions(game, saveGame).Any(version => EncounterMovesetGenerator
            .GenerateEncounters(CreateEntity(generation, (ushort)speciesId, form), ReadOnlyMemory<ushort>.Empty, version)
            .Any(encounter => encounter.Species == speciesId
                && encounter is MysteryGift or EncounterGift1 or EncounterGift2 or EncounterGift3 or EncounterGift3Colo or EncounterGift3JPN or EncounterGift3NY));
    }

    /// <summary>
    /// Returns a value indicating whether every encounter of a species and its earlier stages in the save's game is one
    /// that can never be shiny.
    /// </summary>
    /// <remarks>
    /// Event distributions are left out, because a shiny one may have come from an event. The encounters include eggs and
    /// earlier stages, because a shiny Pokémon stays shiny when it evolves. The games before Generation V lock no
    /// species, so they aren't read.
    /// </remarks>
    /// <param name="speciesId">The stable national species identifier.</param>
    /// <param name="form">The form whose encounters are wanted, 0 for the regular form.</param>
    /// <param name="game">The family of the save's game.</param>
    /// <param name="saveGame">The single game that created the save, or <see langword="null"/> for every game of the family.</param>
    /// <param name="maxSpeciesId">The highest species identifier the game has.</param>
    /// <returns><see langword="true"/> when the game has encounters of the species and none can be shiny.</returns>
    public static bool IsShinyLocked(int speciesId, byte form, GameFamily game, SaveGame? saveGame, int maxSpeciesId)
    {
        var generation = GetGeneration(game);
        if (speciesId <= 0 || speciesId > maxSpeciesId || generation < 5)
        {
            return false;
        }

        var hasLocked = false;
        foreach (var version in GetVersions(game, saveGame))
        {
            // The generator lists the encounters of earlier stages only for a level they can have evolved at.
            var entity = CreateEntity(generation, (ushort)speciesId, form);
            entity.CurrentLevel = 100;
            foreach (var encounter in EncounterMovesetGenerator.GenerateEncounters(entity, ReadOnlyMemory<ushort>.Empty, version))
            {
                if (encounter is MysteryGift || !encounter.Version.Contains(version))
                {
                    continue;
                }

                if (encounter is not IShinyPotential { Shiny: Shiny.Never })
                {
                    return false;
                }

                hasLocked = true;
            }
        }

        return hasLocked;
    }

    // PKHeX.Core names international Blue "Blue [INT]/Green [JP]", because it shares a number with Japanese Green.
    private static string GetGameName(GameStrings strings, GameVersion version)
    {
        var name = strings.gamelist[(int)version];
        var regionStart = name.IndexOf(" [", StringComparison.Ordinal);
        return version == GameVersion.GN && regionStart > 0 ? name[..regionStart] : name;
    }

    private static GameVersion[] GetVersions(GameFamily game, SaveGame? saveGame)
    {
        var versions = GetVersions(game);
        return saveGame is { } single && versions.Contains(ToVersion(single)) ? [ToVersion(single)] : versions;
    }

    private static GameVersion ToVersion(SaveGame game) => game switch
    {
        SaveGame.Emerald => GameVersion.E,
        SaveGame.Black => GameVersion.B,
        SaveGame.White => GameVersion.W,
        SaveGame.Black2 => GameVersion.B2,
        SaveGame.White2 => GameVersion.W2,
        SaveGame.X => GameVersion.X,
        SaveGame.Y => GameVersion.Y,
        SaveGame.OmegaRuby => GameVersion.OR,
        SaveGame.AlphaSapphire => GameVersion.AS,
        SaveGame.Sun => GameVersion.SN,
        SaveGame.Moon => GameVersion.MN,
        SaveGame.UltraSun => GameVersion.US,
        SaveGame.UltraMoon => GameVersion.UM,
        SaveGame.Red => GameVersion.RD,
        SaveGame.Blue => GameVersion.GN,
        SaveGame.Gold => GameVersion.GD,
        SaveGame.Silver => GameVersion.SI,
        SaveGame.Ruby => GameVersion.R,
        SaveGame.Sapphire => GameVersion.S,
        SaveGame.FireRed => GameVersion.FR,
        SaveGame.LeafGreen => GameVersion.LG,
        SaveGame.Diamond => GameVersion.D,
        SaveGame.Pearl => GameVersion.P,
        SaveGame.HeartGold => GameVersion.HG,
        SaveGame.SoulSilver => GameVersion.SS,
        _ => throw new ArgumentOutOfRangeException(nameof(game), game, "The game is not supported.")
    };

    // Only the games of a family with more than one game are converted, because a single game is never listed apart.
    private static SaveGame ToSaveGame(GameVersion version) =>
        Enum.GetValues<SaveGame>().First(game => ToVersion(game) == version);

    private static GameVersion[] GetVersions(GameFamily game) => game switch
    {
        // Japanese Blue, with its own encounters, isn't listed, because FullDex shows the international games.
        GameFamily.RedBlue => [GameVersion.RD, GameVersion.GN],
        GameFamily.Yellow => [GameVersion.YW],
        GameFamily.GoldSilver => [GameVersion.GD, GameVersion.SI],
        GameFamily.Crystal => [GameVersion.C],
        GameFamily.FireRedLeafGreen => [GameVersion.FR, GameVersion.LG],
        GameFamily.RubySapphireEmerald => [GameVersion.R, GameVersion.S, GameVersion.E],
        GameFamily.DiamondPearl => [GameVersion.D, GameVersion.P],
        GameFamily.Platinum => [GameVersion.Pt],
        GameFamily.HeartGoldSoulSilver => [GameVersion.HG, GameVersion.SS],
        GameFamily.BlackWhite => [GameVersion.B, GameVersion.W],
        GameFamily.Black2White2 => [GameVersion.B2, GameVersion.W2],
        GameFamily.XY => [GameVersion.X, GameVersion.Y],
        GameFamily.OmegaRubyAlphaSapphire => [GameVersion.OR, GameVersion.AS],
        GameFamily.SunMoon => [GameVersion.SN, GameVersion.MN],
        GameFamily.UltraSunUltraMoon => [GameVersion.US, GameVersion.UM],
        _ => throw new ArgumentOutOfRangeException(nameof(game), game, "The game family is not supported.")
    };

    private static byte GetGeneration(GameFamily game) => game switch
    {
        GameFamily.RedBlue or GameFamily.Yellow => 1,
        GameFamily.GoldSilver or GameFamily.Crystal => 2,
        GameFamily.FireRedLeafGreen or GameFamily.RubySapphireEmerald => 3,
        GameFamily.DiamondPearl or GameFamily.Platinum or GameFamily.HeartGoldSoulSilver => 4,
        GameFamily.BlackWhite or GameFamily.Black2White2 => 5,
        GameFamily.XY or GameFamily.OmegaRubyAlphaSapphire => 6,
        _ => 7
    };

    private static PKM CreateEntity(byte generation, ushort species, byte form) => generation switch
    {
        1 => new PK1 { Species = species },
        2 => new PK2 { Species = species },
        3 => new PK3 { Species = species },
        4 => new PK4 { Species = species },
        5 => new PK5 { Species = species },
        6 => new PK6 { Species = species },
        _ => new PK7 { Species = species, Form = form }
    };

    private static EncounterMethod? GetMethod(IEncounterable encounter) => encounter switch
    {
        EncounterSlot1 slot => slot.Type switch
        {
            SlotType1.Grass => EncounterMethod.Walking,
            SlotType1.Surf => EncounterMethod.Surfing,
            SlotType1.Old_Rod => EncounterMethod.OldRod,
            SlotType1.Good_Rod => EncounterMethod.GoodRod,
            SlotType1.Super_Rod => EncounterMethod.SuperRod,
            _ => null
        },
        EncounterSlot3 slot => slot.Type switch
        {
            SlotType3.Grass => EncounterMethod.Walking,
            SlotType3.Surf => EncounterMethod.Surfing,
            SlotType3.Old_Rod => EncounterMethod.OldRod,
            SlotType3.Good_Rod => EncounterMethod.GoodRod,
            SlotType3.Super_Rod => EncounterMethod.SuperRod,
            SlotType3.Rock_Smash => EncounterMethod.RockSmash,
            SlotType3.SwarmGrass50 or SlotType3.SwarmFish50 => EncounterMethod.Swarm,
            _ => null
        },
        EncounterSlot4 slot => slot.Type switch
        {
            SlotType4.Grass or SlotType4.Safari_Grass => EncounterMethod.Walking,
            SlotType4.Surf or SlotType4.Safari_Surf => EncounterMethod.Surfing,
            SlotType4.Old_Rod or SlotType4.Safari_Old_Rod => EncounterMethod.OldRod,
            SlotType4.Good_Rod or SlotType4.Safari_Good_Rod => EncounterMethod.GoodRod,
            SlotType4.Super_Rod or SlotType4.Safari_Super_Rod => EncounterMethod.SuperRod,
            SlotType4.Rock_Smash => EncounterMethod.RockSmash,
            SlotType4.Headbutt or SlotType4.HeadbuttSpecial => EncounterMethod.Headbutt,
            SlotType4.BugContest => EncounterMethod.BugContest,
            SlotType4.HoneyTree => EncounterMethod.HoneyTree,
            _ => null
        },
        EncounterSlot5 slot => slot.Type switch
        {
            SlotType5.Standard or SlotType5.Grass => EncounterMethod.Walking,
            SlotType5.Surf => EncounterMethod.Surfing,
            SlotType5.Super_Rod => EncounterMethod.SuperRod,
            SlotType5.Swarm => EncounterMethod.Swarm,
            SlotType5.HiddenGrotto => EncounterMethod.HiddenGrotto,
            _ => null
        },
        EncounterSlot6XY slot => slot.Type switch
        {
            SlotType6.Standard => GetXYStandardMethod(slot),
            SlotType6.Horde => EncounterMethod.Horde,
            // PKHeX.Core files the X and Y ambush tables under grass.
            SlotType6.Grass => EncounterMethod.Ambush,
            _ => null
        },
        EncounterSlot6AO slot => slot.Type switch
        {
            SlotType6.Standard => GetOmegaRubyAlphaSapphireStandardMethod(slot),
            SlotType6.Rock_Smash => EncounterMethod.RockSmash,
            SlotType6.Horde => EncounterMethod.Horde,
            _ => null
        },
        EncounterSlot7 slot => slot.Type == SlotType7.SOS ? EncounterMethod.Sos : EncounterMethod.Wild,
        EncounterStatic7 islandScan when IsIslandScan(islandScan) => EncounterMethod.IslandScan,
        EncounterStatic7 ultraSpace when UltraSpaceLocations.Contains(ultraSpace.Location) => EncounterMethod.UltraWormhole,
        EncounterSlot2 slot => slot.Type switch
        {
            SlotType2.Grass => EncounterMethod.Walking,
            SlotType2.Surf => EncounterMethod.Surfing,
            SlotType2.Old_Rod => EncounterMethod.OldRod,
            SlotType2.Good_Rod => EncounterMethod.GoodRod,
            SlotType2.Super_Rod => EncounterMethod.SuperRod,
            SlotType2.Rock_Smash => EncounterMethod.RockSmash,
            SlotType2.Headbutt => EncounterMethod.Headbutt,
            SlotType2.BugContest => EncounterMethod.BugContest,
            _ => null
        },

        // PKHeX.Core lists the Qwilfish and Remoraid that a phone call brings to Routes 32 and 44 as one-time encounters.
        EncounterStatic2 { Species: (ushort)Species.Qwilfish or (ushort)Species.Remoraid } => EncounterMethod.Swarm,
        // The Generation III to V places that only an event item opens, such as Navel Rock and Flower Paradise, mark their
        // Pokémon as fateful encounters. Later games also mark Pokémon met in the story, such as Deoxys in Omega Ruby.
        // Liberty Garden isn't marked, but these games met a Mythical Pokémon only with an event item, such as the Liberty Pass.
        EncounterStatic3 or EncounterStatic4 or EncounterStatic5
            when encounter is IFatefulEncounterReadOnly { FatefulEncounter: true } || MythicalPokemon.Contains(encounter.Species) =>
            EncounterMethod.EventItem,
        EncounterStatic1 or EncounterStatic2 or EncounterStatic3 or EncounterStatic4 or EncounterStatic5 or EncounterStatic5N or EncounterStatic6 or EncounterStatic7 =>
            EncounterMethod.Special,
        EncounterTrade1 or EncounterTrade2 or EncounterTrade3 or EncounterTrade4PID or EncounterTrade5BW or EncounterTrade5B2W2 or EncounterTrade6 or EncounterTrade7 =>
            EncounterMethod.Trade,
        _ => null
    };

    // PKHeX.Core doesn't mark Island Scan Pokémon. They're the only one-time encounters that know a set of moves, have no
    // fixed Poké Ball or guaranteed perfect IVs, and can be shiny.
    private static bool IsIslandScan(EncounterStatic7 encounter) =>
        encounter.Relearn.HasMoves
        && encounter.FixedBall == Ball.None
        && encounter.FlawlessIVCount == 0
        && encounter.Shiny == Shiny.Random
        && !encounter.IsTotem;

    private static EncounterMethod GetXYStandardMethod(EncounterSlot6XY slot)
    {
        var index = Array.FindIndex(slot.Parent.Slots, candidate => ReferenceEquals(candidate, slot));
        return index switch
        {
            < XYSurfSlot or >= XYTableLength => EncounterMethod.Walking,
            < XYRockSmashSlot => EncounterMethod.Surfing,
            < XYOldRodSlot => EncounterMethod.RockSmash,
            < XYGoodRodSlot => EncounterMethod.OldRod,
            < XYSuperRodSlot => EncounterMethod.GoodRod,
            _ => EncounterMethod.SuperRod
        };
    }

    private static EncounterMethod GetOmegaRubyAlphaSapphireStandardMethod(EncounterSlot6AO slot)
    {
        var index = Array.FindIndex(slot.Parent.Slots, candidate => ReferenceEquals(candidate, slot));
        return index switch
        {
            < OmegaRubyAlphaSapphireDexNavSlot => EncounterMethod.Walking,
            < OmegaRubyAlphaSapphireSurfSlot => EncounterMethod.DexNav,
            < OmegaRubyAlphaSapphireOldRodSlot => EncounterMethod.Surfing,
            < OmegaRubyAlphaSapphireGoodRodSlot => EncounterMethod.OldRod,
            < OmegaRubyAlphaSapphireSuperRodSlot => EncounterMethod.GoodRod,
            _ => EncounterMethod.SuperRod
        };
    }
}
