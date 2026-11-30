using System.Globalization;
using FullDex.Desktop.Resources;
using FullDex.Domain;

namespace FullDex.Desktop;

/// <summary>
/// Describes one type badge in the species info card.
/// </summary>
/// <param name="Type">The type shown by the badge.</param>
internal sealed record PokemonTypeBadge(PokemonType Type)
{
    /// <summary>
    /// Gets the localized type name.
    /// </summary>
    public string Label => UiText.Get($"Type{Type}");

    /// <summary>
    /// Gets the type name in capitals, as the badge shows it.
    /// </summary>
    public string BadgeText => Label.ToUpper(CultureInfo.CurrentCulture);

    /// <summary>
    /// Gets the key of the theme brush that colors the badge.
    /// </summary>
    public string BrushKey => $"PokedexType{Type}Brush";

    /// <summary>
    /// Returns the label, which assistive technologies announce for the badge.
    /// </summary>
    /// <returns>The localized type name.</returns>
    public override string ToString() => Label;
}
