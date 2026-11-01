using FullDex.Application;
using PKHeX.Core;

namespace FullDex.Infrastructure;

/// <summary>
/// Resolves species names from the PKHeX.Core reference strings.
/// </summary>
public sealed class PkhexSpeciesNameProvider : ISpeciesNameProvider
{
    /// <summary>
    /// Gets the display name for a species identifier.
    /// </summary>
    /// <param name="speciesId">The stable species identifier.</param>
    /// <returns>The display name, or <see langword="null"/> when no name is available.</returns>
    public string? GetName(int speciesId)
    {
        var names = GameInfo.Strings.Species;
        return speciesId > 0 && speciesId < names.Count
            ? names[speciesId]
            : null;
    }
}
