namespace FullDex.Application;

/// <summary>
/// Provides display names for stable species identifiers.
/// </summary>
public interface ISpeciesNameProvider
{
    /// <summary>
    /// Gets the display name for a species identifier.
    /// </summary>
    /// <param name="speciesId">The stable species identifier.</param>
    /// <returns>The display name, or <see langword="null"/> when no name is available.</returns>
    string? GetName(int speciesId);
}
