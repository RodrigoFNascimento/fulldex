namespace FullDex.Application;

/// <summary>
/// Provides localized names of game objects, such as abilities.
/// </summary>
public interface IGameTextProvider
{
    /// <summary>
    /// Gets the localized name of an ability.
    /// </summary>
    /// <param name="abilityId">The ability identifier in the games' internal numbering.</param>
    /// <param name="languageCode">The two-letter code of the preferred language, for example <c>en</c> or <c>es</c>. English is used when the language has no text.</param>
    /// <param name="cancellationToken">The token used to cancel the request.</param>
    /// <returns>The ability name.</returns>
    /// <exception cref="GameTextUnavailableException">Thrown when the name cannot be retrieved or is invalid.</exception>
    ValueTask<string> GetAbilityNameAsync(int abilityId, string languageCode, CancellationToken cancellationToken = default);
}

/// <summary>
/// Indicates that a localized game text could not be retrieved or failed validation.
/// </summary>
public sealed class GameTextUnavailableException : Exception
{
    /// <summary>
    /// Initializes the exception with a message.
    /// </summary>
    /// <param name="message">The failure message.</param>
    public GameTextUnavailableException(string message)
        : base(message)
    {
    }

    /// <summary>
    /// Initializes the exception with a message and the exception that caused it.
    /// </summary>
    /// <param name="message">The failure message.</param>
    /// <param name="innerException">The exception that caused the failure.</param>
    public GameTextUnavailableException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}
