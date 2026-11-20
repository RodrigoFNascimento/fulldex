using FullDex.Desktop.Resources;
using FullDex.Domain;

namespace FullDex.Desktop;

/// <summary>
/// Describes one Pokédex the species list can show: the national Pokédex or a regional one.
/// </summary>
/// <param name="Pokedex">The regional Pokédex, or <see langword="null"/> for the national Pokédex.</param>
/// <param name="Label">The localized label shown for the option.</param>
internal sealed record PokedexViewOption(RegionalPokedex? Pokedex, string Label)
{
    /// <summary>
    /// Gets the option for the national Pokédex.
    /// </summary>
    public static PokedexViewOption National => new(null, UiText.PokedexNational);

    /// <summary>
    /// Creates the option for a regional Pokédex, labeled with its region name.
    /// </summary>
    /// <param name="pokedex">The regional Pokédex.</param>
    /// <returns>The regional option.</returns>
    public static PokedexViewOption ForRegion(RegionalPokedex pokedex) => new(pokedex, GetRegionName(pokedex));

    /// <summary>
    /// Returns the label, which assistive technologies announce for the option.
    /// </summary>
    /// <returns>The localized label.</returns>
    public override string ToString() => Label;

    private static string GetRegionName(RegionalPokedex pokedex) => pokedex switch
    {
        RegionalPokedex.Kanto => UiText.RegionKanto,
        RegionalPokedex.Hoenn => UiText.RegionHoenn,
        RegionalPokedex.OriginalSinnoh or RegionalPokedex.ExtendedSinnoh => UiText.RegionSinnoh,
        RegionalPokedex.UpdatedJohto => UiText.RegionJohto,
        RegionalPokedex.OriginalUnova or RegionalPokedex.UpdatedUnova => UiText.RegionUnova,
        _ => throw new ArgumentOutOfRangeException(nameof(pokedex), pokedex, "The regional Pokédex is not supported.")
    };
}
