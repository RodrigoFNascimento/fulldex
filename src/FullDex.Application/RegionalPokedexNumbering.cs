using FullDex.Domain;

namespace FullDex.Application;

/// <summary>
/// Pairs a species with its number in a regional Pokédex.
/// </summary>
/// <param name="RegionalNumber">The species number in the regional Pokédex. Some regional Pokédexes start at zero.</param>
/// <param name="SpeciesId">The stable national species identifier.</param>
public sealed record RegionalPokedexEntry(int RegionalNumber, int SpeciesId);

/// <summary>
/// Provides the species and numbering of a regional Pokédex.
/// </summary>
public interface IRegionalPokedexProvider
{
    /// <summary>
    /// Gets the entries of a regional Pokédex, ordered by regional number.
    /// </summary>
    /// <param name="pokedex">The regional Pokédex to get.</param>
    /// <param name="cancellationToken">The token used to cancel the request.</param>
    /// <returns>The regional entries, ordered by regional number.</returns>
    /// <exception cref="RegionalPokedexUnavailableException">Thrown when the numbering cannot be retrieved or is invalid.</exception>
    ValueTask<IReadOnlyList<RegionalPokedexEntry>> GetEntriesAsync(
        RegionalPokedex pokedex,
        CancellationToken cancellationToken = default);
}

/// <summary>
/// Indicates that regional Pokédex numbering could not be retrieved or failed validation.
/// </summary>
public sealed class RegionalPokedexUnavailableException : Exception
{
    /// <summary>
    /// Initializes the exception with a message.
    /// </summary>
    /// <param name="message">The failure message.</param>
    public RegionalPokedexUnavailableException(string message)
        : base(message)
    {
    }

    /// <summary>
    /// Initializes the exception with a message and the exception that caused it.
    /// </summary>
    /// <param name="message">The failure message.</param>
    /// <param name="innerException">The exception that caused the failure.</param>
    public RegionalPokedexUnavailableException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}
