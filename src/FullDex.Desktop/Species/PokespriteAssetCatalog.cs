using System.Globalization;
using System.Text;
using FullDex.Domain;

namespace FullDex.Desktop;

/// <summary>
/// Creates links to the externally hosted PokéSprite assets.
/// </summary>
internal static class PokespriteAssetCatalog
{
    private const string RegularFolder = "/regular/";
    private const string ShinyFolder = "/shiny/";
    private const string BaseUrl = "https://raw.githubusercontent.com/msikma/pokesprite/master/pokemon-gen8" + RegularFolder;

    /// <summary>
    /// Gets the regular PokéSprite URL for a display name.
    /// </summary>
    /// <param name="name">The species display name.</param>
    /// <param name="form">The regional form whose sprite is wanted, or <see langword="null"/> for the regular form.</param>
    /// <returns>The external sprite URL, or <see langword="null"/> when the name is empty.</returns>
    public static string? GetRegularSpriteUrl(string name, RegionalForm? form = null)
    {
        ArgumentNullException.ThrowIfNull(name);

        var slug = CreateSlug(name);
        var suffix = form switch
        {
            null => string.Empty,
            RegionalForm.Alolan => "-alola",
            _ => throw new ArgumentOutOfRangeException(nameof(form), form, "The regional form is not supported.")
        };
        return slug.Length == 0 ? null : $"{BaseUrl}{slug}{suffix}.png";
    }

    /// <summary>
    /// Gets the regular PokéSprite URL of one of a species' forms.
    /// </summary>
    /// <param name="name">The species display name.</param>
    /// <param name="form">The form number, where 0 is the regular form.</param>
    /// <param name="englishFormName">The form's English name, for example "Sandy" or "Poké Ball", or <see langword="null"/> when it has none.</param>
    /// <returns>
    /// The external sprite URL, which is the species' own sprite for its regular form, or <see langword="null"/> when the
    /// name is empty.
    /// </returns>
    /// <remarks>
    /// PokéSprite names a form's sprite after the species and the form, such as <c>burmy-sandy.png</c>. A few names differ
    /// from the games' form names, such as Pikachu's caps and Genesect's drives. Vivillon's own sprite shows the Meadow
    /// pattern, not Icy Snow, which is its form 0.
    /// </remarks>
    public static string? GetFormSpriteUrl(string name, int form, string? englishFormName)
    {
        ArgumentNullException.ThrowIfNull(name);

        var slug = CreateSlug(name);
        if (slug.Length == 0)
        {
            return null;
        }

        // Unown's last two forms are named with punctuation, which a slug drops.
        var formSlug = englishFormName switch
        {
            "!" => "exclamation",
            "?" => "question",
            _ => CreateSlug(englishFormName ?? string.Empty)
        };
        var suffix = GetFormSuffix(slug, form, formSlug);
        return $"{BaseUrl}{slug}{(suffix.Length == 0 ? string.Empty : $"-{suffix}")}.png";
    }

    /// <summary>
    /// Gets the shiny version of a regular PokéSprite URL, which has the same file name in another folder.
    /// </summary>
    /// <param name="regularUrl">The URL of a regular sprite, or <see langword="null"/>.</param>
    /// <returns>The external URL of the shiny sprite, or <see langword="null"/> when there's no regular one.</returns>
    public static string? GetShinySpriteUrl(string? regularUrl) =>
        regularUrl?.Replace(RegularFolder, ShinyFolder, StringComparison.Ordinal);

    private static string GetFormSuffix(string speciesSlug, int form, string formSlug) => (speciesSlug, formSlug) switch
    {
        ("vivillon", "meadow") => string.Empty,
        ("vivillon", _) => formSlug,
        _ when form == 0 || formSlug.Length == 0 => string.Empty,
        ("pikachu", "original" or "hoenn" or "sinnoh" or "unova" or "kalos" or "alola" or "partner" or "world") => $"{formSlug}-cap",
        ("pichu", "spiky") => "spiky-eared",
        ("basculin", _) => $"{formSlug}-striped",
        ("genesect", "water") => "douse",
        ("genesect", "electric") => "shock",
        ("genesect", "fire") => "burn",
        ("genesect", "ice") => "chill",
        ("minior", _) when formSlug.StartsWith("c-", StringComparison.Ordinal) => formSlug[2..],
        _ => formSlug
    };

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