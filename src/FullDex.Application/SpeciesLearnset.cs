using FullDex.Domain;

namespace FullDex.Application;

/// <summary>
/// Contains the moves a species learns in one game, by learn method.
/// </summary>
/// <param name="LevelUp">The level-up moves in learn order, or <see langword="null"/> when the games that share the save's regional Pokédex disagree on them.</param>
/// <param name="Machines">The TM and HM moves in machine order, TMs first, or <see langword="null"/> when the games disagree on them.</param>
/// <param name="Egg">The egg moves, or <see langword="null"/> when the games disagree on them.</param>
/// <param name="Tutor">The move tutor moves, or <see langword="null"/> when the games disagree on them.</param>
public sealed record SpeciesLearnset(
    IReadOnlyList<LearnableMove>? LevelUp,
    IReadOnlyList<LearnableMove>? Machines,
    IReadOnlyList<LearnableMove>? Egg,
    IReadOnlyList<LearnableMove>? Tutor);

/// <summary>
/// Describes one move a species learns.
/// </summary>
/// <param name="MoveId">The move identifier in the games' internal numbering.</param>
/// <param name="Name">The localized move name.</param>
/// <param name="Type">The move's type in the save's generation, or <see langword="null"/> for a move without one, such as Curse before Generation V.</param>
/// <param name="Level">The level a level-up move is learned at, or <see langword="null"/> for other methods.</param>
/// <param name="Machine">The machine that teaches the move, for example <c>TM24</c> or <c>HM03</c>, or <see langword="null"/> for other methods.</param>
public sealed record LearnableMove(int MoveId, string Name, PokemonType? Type, int? Level = null, string? Machine = null);

/// <summary>
/// Contains the battle values of a move in one game that the learnset doesn't include.
/// </summary>
/// <param name="Power">The base power, or <see langword="null"/> for a move without fixed power, such as a status move or Low Kick.</param>
/// <param name="DamageClass">The move's own category, as Generation IV and later games define it.</param>
public sealed record MoveBattleData(int? Power, MoveCategory DamageClass);

/// <summary>
/// Provides the battle values of moves as the save's generation defines them.
/// </summary>
public interface IMoveDataProvider
{
    /// <summary>
    /// Gets the power and category of a move in the save's game.
    /// </summary>
    /// <param name="moveId">The move identifier in the games' internal numbering.</param>
    /// <param name="game">The regional Pokédex of the save's game, which selects that game's power.</param>
    /// <param name="cancellationToken">The token used to cancel the request.</param>
    /// <returns>The move's power and category.</returns>
    /// <exception cref="MoveDataUnavailableException">Thrown when the data cannot be retrieved or is invalid.</exception>
    ValueTask<MoveBattleData> GetMoveAsync(int moveId, RegionalPokedex game, CancellationToken cancellationToken = default);
}

/// <summary>
/// Indicates that the battle values of a move could not be retrieved or failed validation.
/// </summary>
public sealed class MoveDataUnavailableException : Exception
{
    /// <summary>
    /// Initializes the exception with a message.
    /// </summary>
    /// <param name="message">The failure message.</param>
    public MoveDataUnavailableException(string message)
        : base(message)
    {
    }

    /// <summary>
    /// Initializes the exception with a message and the exception that caused it.
    /// </summary>
    /// <param name="message">The failure message.</param>
    /// <param name="innerException">The exception that caused the failure.</param>
    public MoveDataUnavailableException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}
