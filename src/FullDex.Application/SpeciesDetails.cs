using FullDex.Domain;

namespace FullDex.Application;

/// <summary>
/// Contains the Pokédex entry of a species: its category, types, size, and description.
/// </summary>
/// <param name="SpeciesId">The stable national species identifier.</param>
/// <param name="Category">The localized category, for example "Cruel Pokémon".</param>
/// <param name="Types">The one or two types of the species, primary type first.</param>
/// <param name="HeightMeters">The height in meters.</param>
/// <param name="WeightKilograms">The weight in kilograms.</param>
/// <param name="Description">The localized Pokédex description, or <see langword="null"/> when none is available.</param>
public sealed record SpeciesDetails(
    int SpeciesId,
    string Category,
    IReadOnlyList<PokemonType> Types,
    decimal HeightMeters,
    decimal WeightKilograms,
    string? Description);

/// <summary>
/// Provides the Pokédex entry of a species.
/// </summary>
public interface ISpeciesDetailsProvider
{
    /// <summary>
    /// Gets the Pokédex entry of a species as the save's game shows it.
    /// </summary>
    /// <param name="speciesId">The stable national species identifier.</param>
    /// <param name="game">The family of the save's game, which selects that generation's types and the game's description, or <see langword="null"/> for the latest data.</param>
    /// <param name="languageCode">The two-letter code of the preferred language, for example <c>en</c> or <c>es</c>. English is used when the language has no text.</param>
    /// <param name="form">The regional form the save's game uses for the species, whose types, height, and weight the entry shows, or <see langword="null"/> for the regular form.</param>
    /// <param name="cancellationToken">The token used to cancel the request.</param>
    /// <returns>The Pokédex entry of the species.</returns>
    /// <exception cref="SpeciesDetailsUnavailableException">Thrown when the entry cannot be retrieved or is invalid.</exception>
    ValueTask<SpeciesDetails> GetDetailsAsync(
        int speciesId,
        GameFamily? game,
        string languageCode,
        RegionalForm? form = null,
        CancellationToken cancellationToken = default);
}

/// <summary>
/// Indicates that the Pokédex entry of a species could not be retrieved or failed validation.
/// </summary>
public sealed class SpeciesDetailsUnavailableException : Exception
{
    /// <summary>
    /// Initializes the exception with a message.
    /// </summary>
    /// <param name="message">The failure message.</param>
    public SpeciesDetailsUnavailableException(string message)
        : base(message)
    {
    }

    /// <summary>
    /// Initializes the exception with a message and the exception that caused it.
    /// </summary>
    /// <param name="message">The failure message.</param>
    /// <param name="innerException">The exception that caused the failure.</param>
    public SpeciesDetailsUnavailableException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}
