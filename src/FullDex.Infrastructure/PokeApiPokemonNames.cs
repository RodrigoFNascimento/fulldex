using System.Globalization;
using FullDex.Domain;
using PKHeX.Core;

namespace FullDex.Infrastructure;

/// <summary>
/// Names the PokéAPI <c>pokemon</c> resource of a species' form.
/// </summary>
internal static class PokeApiPokemonNames
{
    /// <summary>
    /// Gets the PokéAPI <c>pokemon</c> resource name of a species' form.
    /// </summary>
    /// <param name="speciesId">The stable national species identifier.</param>
    /// <param name="form">The regional form, or <see langword="null"/> for the regular form.</param>
    /// <returns>
    /// The species number for the regular form, which PokéAPI also uses for its default form, or the form's name, such
    /// as <c>rattata-alola</c>, which PokéAPI builds from the English species name.
    /// </returns>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when the regional form isn't supported.</exception>
    public static string GetResourceName(int speciesId, RegionalForm? form) => form switch
    {
        null => speciesId.ToString(CultureInfo.InvariantCulture),
        RegionalForm.Alolan => $"{GameInfo.GetStrings("en").specieslist[speciesId].ToLowerInvariant()}-alola",
        _ => throw new ArgumentOutOfRangeException(nameof(form), form, "The regional form is not supported.")
    };

    /// <summary>
    /// Gets the suffix that keeps a form's cache files apart from the regular form's.
    /// </summary>
    /// <param name="form">The regional form, or <see langword="null"/> for the regular form.</param>
    /// <returns>An empty suffix for the regular form, or a suffix such as <c>-alola</c>.</returns>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when the regional form isn't supported.</exception>
    public static string GetCacheSuffix(RegionalForm? form) => form switch
    {
        null => string.Empty,
        RegionalForm.Alolan => "-alola",
        _ => throw new ArgumentOutOfRangeException(nameof(form), form, "The regional form is not supported.")
    };
}
