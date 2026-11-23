using System.Globalization;
using System.Text;

namespace FullDex.Desktop;

/// <summary>
/// Creates links to the externally hosted PokéSprite assets.
/// </summary>
internal static class PokespriteAssetCatalog
{
    private const string BaseUrl = "https://raw.githubusercontent.com/msikma/pokesprite/master/pokemon-gen8/regular/";

    /// <summary>
    /// Gets the regular PokéSprite URL for a display name.
    /// </summary>
    /// <param name="name">The species display name.</param>
    /// <returns>The external sprite URL, or <see langword="null"/> when the name is empty.</returns>
    public static string? GetRegularSpriteUrl(string name)
    {
        ArgumentNullException.ThrowIfNull(name);

        var slug = CreateSlug(name);
        return slug.Length == 0 ? null : $"{BaseUrl}{slug}.png";
    }

    private static string CreateSlug(string name)
    {
        var slug = RemoveAccents(name.Trim().ToLowerInvariant())
            .Replace("♀", "-f", StringComparison.Ordinal)
            .Replace("♂", "-m", StringComparison.Ordinal);
        var result = new StringBuilder(slug.Length);
        var pendingHyphen = false;

        foreach (var character in slug)
        {
            if (char.IsLetterOrDigit(character))
            {
                if (pendingHyphen && result.Length > 0)
                {
                    result.Append('-');
                }

                result.Append(character);
                pendingHyphen = false;
            }
            else if (character is '-' or ' ')
            {
                pendingHyphen = true;
            }
        }

        return result.ToString().Trim('-');
    }

    private static string RemoveAccents(string name)
    {
        var decomposed = name.Normalize(NormalizationForm.FormD);
        var result = new StringBuilder(decomposed.Length);
        foreach (var character in decomposed)
        {
            if (CharUnicodeInfo.GetUnicodeCategory(character) != UnicodeCategory.NonSpacingMark)
            {
                result.Append(character);
            }
        }

        return result.ToString().Normalize(NormalizationForm.FormC);
    }
}