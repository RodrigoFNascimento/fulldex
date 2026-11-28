using FullDex.Application;
using FullDex.Domain;
using PKHeX.Core;

namespace FullDex.Infrastructure;

/// <summary>
/// Builds per-game learnsets from the learn sources bundled with PKHeX.Core.
/// </summary>
/// <remarks>
/// A game family can include games whose learnsets differ, such as Ruby and Sapphire, which have no move
/// tutors, and Emerald. The save doesn't say which of those games created it, so a learn method is left out when the
/// games disagree on it. Move names come from the PKHeX.Core text of the requested language.
/// </remarks>
internal static class PkhexLearnsets
{
    private const int GameBoyTechnicalMachines = 50;
    private const int GenerationFiveTechnicalMachines = 95;
    private const int GenerationSixTechnicalMachines = 100;

    // FireRed and LeafGreen teach the first 15 moves of the Generation III tutor table, which Emerald extends.
    private static readonly HashSet<ushort> FireRedLeafGreenTutorMoves =
    [
        (ushort)Move.MegaPunch, (ushort)Move.SwordsDance, (ushort)Move.MegaKick, (ushort)Move.BodySlam,
        (ushort)Move.DoubleEdge, (ushort)Move.Counter, (ushort)Move.SeismicToss, (ushort)Move.Mimic,
        (ushort)Move.Metronome, (ushort)Move.SoftBoiled, (ushort)Move.DreamEater, (ushort)Move.ThunderWave,
        (ushort)Move.Explosion, (ushort)Move.RockSlide, (ushort)Move.Substitute
    ];

    /// <summary>
    /// Creates the learnset of a species as the save's game defines it.
    /// </summary>
    /// <param name="speciesId">The stable national species identifier.</param>
    /// <param name="form">The form whose moves are wanted, 0 for the regular form.</param>
    /// <param name="game">The family of the save's game.</param>
    /// <param name="maxSpeciesId">The highest species identifier the game has.</param>
    /// <param name="languageCode">The two-letter code of the language of move names. English is used for languages PKHeX.Core doesn't have.</param>
    /// <returns>The learnset, or <see langword="null"/> when the game doesn't have the species.</returns>
    public static SpeciesLearnset? Create(int speciesId, byte form, GameFamily game, int maxSpeciesId, string languageCode)
    {
        if (speciesId <= 0 || speciesId > maxSpeciesId)
        {
            return null;
        }

        var species = (ushort)speciesId;
        var moveNames = GameInfo.GetStrings(languageCode).movelist;
        var context = GetContext(game);
        var games = GetGames(game).Select(version => new GameLearnset(version, species, form, context, moveNames)).ToArray();

        return new SpeciesLearnset(
            Agree(games.Select(learnset => learnset.LevelUp)),
            Agree(games.Select(learnset => learnset.Machines)),
            Agree(games.Select(learnset => learnset.Egg)),
            Agree(games.Select(learnset => learnset.Tutor)));
    }

    private static IReadOnlyList<LearnableMove>? Agree(IEnumerable<IReadOnlyList<LearnableMove>> lists)
    {
        var all = lists.ToArray();
        return all.All(list => list.SequenceEqual(all[0])) ? all[0] : null;
    }

    private static EntityContext GetContext(GameFamily game) => game switch
    {
        GameFamily.RedBlue or GameFamily.Yellow => EntityContext.Gen1,
        GameFamily.GoldSilver or GameFamily.Crystal => EntityContext.Gen2,
        GameFamily.FireRedLeafGreen or GameFamily.RubySapphireEmerald => EntityContext.Gen3,
        GameFamily.DiamondPearl or GameFamily.Platinum or GameFamily.HeartGoldSoulSilver => EntityContext.Gen4,
        GameFamily.BlackWhite or GameFamily.Black2White2 => EntityContext.Gen5,
        GameFamily.XY or GameFamily.OmegaRubyAlphaSapphire => EntityContext.Gen6,
        _ => EntityContext.Gen7
    };

    private static GameVersion[] GetGames(GameFamily game) => game switch
    {
        GameFamily.RedBlue => [GameVersion.RB],
        GameFamily.Yellow => [GameVersion.YW],
        GameFamily.GoldSilver => [GameVersion.GS],
        GameFamily.Crystal => [GameVersion.C],
        GameFamily.FireRedLeafGreen => [GameVersion.FR, GameVersion.LG],
        GameFamily.RubySapphireEmerald => [GameVersion.RS, GameVersion.E],
        GameFamily.DiamondPearl => [GameVersion.DP],
        GameFamily.Platinum => [GameVersion.Pt],
        GameFamily.HeartGoldSoulSilver => [GameVersion.HGSS],
        GameFamily.BlackWhite => [GameVersion.BW],
        GameFamily.Black2White2 => [GameVersion.B2W2],
        GameFamily.XY => [GameVersion.XY],
        GameFamily.OmegaRubyAlphaSapphire => [GameVersion.ORAS],
        GameFamily.SunMoon => [GameVersion.SM],
        GameFamily.UltraSunUltraMoon => [GameVersion.USUM],
        _ => throw new ArgumentOutOfRangeException(nameof(game), game, "The game family is not supported.")
    };

    /// <summary>
    /// Holds the learnset of a species in one game.
    /// </summary>
    private sealed class GameLearnset
    {
        private readonly GameVersion version;
        private readonly ushort species;
        private readonly byte form;
        private readonly EntityContext context;
        private readonly IReadOnlyList<string> moveNames;

        public GameLearnset(GameVersion version, ushort species, byte form, EntityContext context, IReadOnlyList<string> moveNames)
        {
            this.version = version;
            this.species = species;
            this.form = form;
            this.context = context;
            this.moveNames = moveNames;

            var source = GetSource();
            var learnset = source.GetLearnset(species, form);
            LevelUp = learnset.GetAllMoves().ToArray()
                .Zip(learnset.GetAllLevels().ToArray(), (move, level) => CreateMove(move, level: level))
                .ToArray();
            Machines = GetMoves(source, MoveSourceType.Machine)
                .Select(move => CreateMove(move, machine: GetMachine(move)))
                .Where(move => move.Machine is not null)
                .OrderBy(move => move.Machine![0] == 'H')
                .ThenBy(move => move.Machine, StringComparer.Ordinal)
                .ToArray();
            Egg = source is IEggSource eggSource
                ? SortByName(eggSource.GetEggMoves(species, form).ToArray().Select(move => CreateMove(move)))
                : [];
            Tutor = SortByName(GetTutorMoves(source).Select(move => CreateMove(move)));
        }

        public IReadOnlyList<LearnableMove> LevelUp { get; }

        public IReadOnlyList<LearnableMove> Machines { get; }

        public IReadOnlyList<LearnableMove> Egg { get; }

        public IReadOnlyList<LearnableMove> Tutor { get; }

        private static LearnableMove[] SortByName(IEnumerable<LearnableMove> moves) =>
            moves.DistinctBy(move => move.MoveId).OrderBy(move => move.Name, StringComparer.CurrentCulture).ToArray();

        private ILearnSource GetSource() => version switch
        {
            GameVersion.RB => LearnSource1RB.Instance,
            GameVersion.YW => LearnSource1YW.Instance,
            GameVersion.GS => LearnSource2GS.Instance,
            GameVersion.C => LearnSource2C.Instance,
            GameVersion.FR => LearnSource3FR.Instance,
            GameVersion.LG => LearnSource3LG.Instance,
            GameVersion.RS => LearnSource3RS.Instance,
            GameVersion.E => LearnSource3E.Instance,
            GameVersion.DP => LearnSource4DP.Instance,
            GameVersion.Pt => LearnSource4Pt.Instance,
            GameVersion.HGSS => LearnSource4HGSS.Instance,
            GameVersion.BW => LearnSource5BW.Instance,
            GameVersion.B2W2 => LearnSource5B2W2.Instance,
            GameVersion.XY => LearnSource6XY.Instance,
            GameVersion.ORAS => LearnSource6AO.Instance,
            GameVersion.SM => LearnSource7SM.Instance,
            _ => LearnSource7USUM.Instance
        };

        private PKM CreateEntity() => context switch
        {
            EntityContext.Gen1 => new PK1 { Species = species },
            EntityContext.Gen2 => new PK2 { Species = species },
            EntityContext.Gen3 => new PK3 { Species = species },
            EntityContext.Gen4 => new PK4 { Species = species },
            EntityContext.Gen5 => new PK5 { Species = species },
            EntityContext.Gen6 => new PK6 { Species = species, Form = form },
            _ => new PK7 { Species = species, Form = form }
        };

        private IEnumerable<ushort> GetMoves(ILearnSource source, MoveSourceType types)
        {
            var learnable = new bool[moveNames.Count];
            var criteria = new EvoCriteria { Species = species, Form = form, LevelMin = 1, LevelMax = 100 };
            source.GetAllMoves(learnable, CreateEntity(), criteria, types);
            return Enumerable.Range(1, learnable.Length - 1).Where(move => learnable[move]).Select(move => (ushort)move);
        }

        private IEnumerable<ushort> GetTutorMoves(ILearnSource source)
        {
            if (version is GameVersion.DP or GameVersion.Pt)
            {
                // PKHeX.Core can't list Diamond, Pearl, and Platinum special tutors, so they come from its per-move species lists.
                return GetMoves(source, MoveSourceType.TypeTutor | MoveSourceType.EnhancedTutor).Concat(GetSinnohSpecialTutorMoves());
            }

            var moves = GetMoves(source, MoveSourceType.AllTutors);
            return version is GameVersion.FR or GameVersion.LG
                ? moves.Concat(GetMoves(LearnSource3E.Instance, MoveSourceType.SpecialTutor).Where(FireRedLeafGreenTutorMoves.Contains))
                : moves;
        }

        private IEnumerable<ushort> GetSinnohSpecialTutorMoves()
        {
            if (PersonalInfo4.SpecialTutorBlastBurn.Contains(species))
            {
                yield return (ushort)Move.BlastBurn;
            }

            if (PersonalInfo4.SpecialTutorHydroCannon.Contains(species))
            {
                yield return (ushort)Move.HydroCannon;
            }

            if (PersonalInfo4.SpecialTutorFrenzyPlant.Contains(species))
            {
                yield return (ushort)Move.FrenzyPlant;
            }

            if (PersonalInfo4.SpecialTutorDracoMeteor.Contains(species))
            {
                yield return (ushort)Move.DracoMeteor;
            }
        }

        private string? GetMachine(ushort move)
        {
            static int IndexOf(ReadOnlySpan<ushort> moves, ushort move) => moves.IndexOf(move);

            var (technical, hidden) = context switch
            {
                // The Game Boy games have fewer than 256 moves, so their machine tables store each move in one byte.
                EntityContext.Gen1 => Split(move <= byte.MaxValue ? PersonalInfo1.MachineMoves.IndexOf((byte)move) : -1, GameBoyTechnicalMachines),
                EntityContext.Gen2 => Split(move <= byte.MaxValue ? PersonalInfo2.MachineMoves.IndexOf((byte)move) : -1, GameBoyTechnicalMachines),
                EntityContext.Gen3 => (IndexOf(PersonalInfo3.MachineMovesTechnical, move), IndexOf(PersonalInfo3.MachineMovesHidden, move)),
                EntityContext.Gen4 => (
                    IndexOf(PersonalInfo4.MachineMovesTechnical, move),
                    IndexOf(version == GameVersion.HGSS ? PersonalInfo4.MachineMovesHiddenHGSS : PersonalInfo4.MachineMovesHiddenDPPt, move)),
                EntityContext.Gen5 => Split(IndexOf(PersonalInfo5BW.MachineMoves, move), GenerationFiveTechnicalMachines),
                EntityContext.Gen6 => Split(
                    IndexOf(version == GameVersion.XY ? LearnSource6XY.MachineMoves : LearnSource6AO.MachineMoves, move),
                    GenerationSixTechnicalMachines),
                // Generation VII has no HMs.
                _ => (IndexOf(PersonalInfo7.MachineMoves, move), -1)
            };
            return technical >= 0 ? $"TM{technical + 1:00}" : hidden >= 0 ? $"HM{hidden + 1:00}" : null;
        }

        private static (int Technical, int Hidden) Split(int index, int technicalMachines) =>
            index < 0 ? (-1, -1)
            : index < technicalMachines ? (index, -1)
            : (-1, index - technicalMachines);

        // Generation VI added the Fairy type, which PKHeX.Core numbers after Dark.
        private PokemonType GetLastType() => context >= EntityContext.Gen6 ? PokemonType.Fairy : PokemonType.Dark;

        private LearnableMove CreateMove(ushort move, int? level = null, string? machine = null)
        {
            var type = MoveInfo.GetType(move, context);
            return new LearnableMove(
                move,
                move < moveNames.Count ? moveNames[move] : move.ToString(System.Globalization.CultureInfo.InvariantCulture),
                type <= (byte)GetLastType() ? (PokemonType)type : null,
                level,
                machine);
        }
    }
}
