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
/// Entree Forest are left out. Area and game names come from the PKHeX.Core text of the requested language.
/// </remarks>
internal static class PkhexLocations
{
    /// <summary>
    /// Lists the areas and encounter methods of a species in the save's game.
    /// </summary>
    /// <param name="speciesId">The stable national species identifier.</param>
    /// <param name="game">The regional Pokédex of the save's game.</param>
    /// <param name="saveGame">The single game that created the save, or <see langword="null"/> for every game of the regional Pokédex.</param>
    /// <param name="maxSpeciesId">The highest species identifier the game has.</param>
    /// <param name="languageCode">The two-letter code of the language of area and game names. English is used for languages PKHeX.Core doesn't have.</param>
    /// <returns>The locations in table order, or <see langword="null"/> when the game doesn't have the species.</returns>
    public static IReadOnlyList<SpeciesLocation>? Create(int speciesId, RegionalPokedex game, SaveGame? saveGame, int maxSpeciesId, string languageCode)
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
            var entity = CreateEntity(generation, (ushort)speciesId);
            foreach (var encounter in EncounterMovesetGenerator.GenerateEncounters(entity, ReadOnlyMemory<ushort>.Empty, version))
            {
                if (encounter.Species == speciesId
                    && !encounter.IsEgg
                    && encounter.Version.Contains(version)
                    && encounter is ILocation location
                    && GetMethod(encounter) is { } method)
                {
                    found.Add((location.Location, method, encounter.LevelMin, encounter.LevelMax, version));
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
                        : versions.Where(groupVersions.Contains).Select(version => strings.gamelist[(int)version]).ToArray(),
                    group.Key.Location);
            })
            .ToArray();
    }

    private static GameVersion[] GetVersions(RegionalPokedex game, SaveGame? saveGame)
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
        _ => throw new ArgumentOutOfRangeException(nameof(game), game, "The game is not supported.")
    };

    private static GameVersion[] GetVersions(RegionalPokedex game) => game switch
    {
        RegionalPokedex.Kanto => [GameVersion.FR, GameVersion.LG],
        RegionalPokedex.Hoenn => [GameVersion.R, GameVersion.S, GameVersion.E],
        RegionalPokedex.OriginalSinnoh => [GameVersion.D, GameVersion.P],
        RegionalPokedex.ExtendedSinnoh => [GameVersion.Pt],
        RegionalPokedex.UpdatedJohto => [GameVersion.HG, GameVersion.SS],
        RegionalPokedex.OriginalUnova => [GameVersion.B, GameVersion.W],
        RegionalPokedex.UpdatedUnova => [GameVersion.B2, GameVersion.W2],
        _ => throw new ArgumentOutOfRangeException(nameof(game), game, "The regional Pokédex is not supported.")
    };

    private static byte GetGeneration(RegionalPokedex game) => game switch
    {
        RegionalPokedex.Kanto or RegionalPokedex.Hoenn => 3,
        RegionalPokedex.OriginalSinnoh or RegionalPokedex.ExtendedSinnoh or RegionalPokedex.UpdatedJohto => 4,
        _ => 5
    };

    private static PKM CreateEntity(byte generation, ushort species) => generation switch
    {
        3 => new PK3 { Species = species },
        4 => new PK4 { Species = species },
        _ => new PK5 { Species = species }
    };

    private static EncounterMethod? GetMethod(IEncounterable encounter) => encounter switch
    {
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
        EncounterStatic3 or EncounterStatic4 or EncounterStatic5 or EncounterStatic5N => EncounterMethod.Special,
        EncounterTrade3 or EncounterTrade4PID or EncounterTrade5BW or EncounterTrade5B2W2 => EncounterMethod.Trade,
        _ => null
    };
}
