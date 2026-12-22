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
    /// Creates the option for a regional Pokédex, labeled with its name.
    /// </summary>
    /// <param name="pokedex">The regional Pokédex.</param>
    /// <returns>The regional option.</returns>
    public static PokedexViewOption ForPokedex(RegionalPokedex pokedex) => new(pokedex, GetLabel(pokedex));

    /// <summary>
    /// Creates the options the species list offers: the national Pokédex first, then each regional Pokédex in order.
    /// </summary>
    /// <param name="regionalPokedexes">The regional Pokédexes of the save's game family.</param>
    /// <returns>The national option followed by one option per regional Pokédex.</returns>
    public static IReadOnlyList<PokedexViewOption> Create(IEnumerable<RegionalPokedex> regionalPokedexes) =>
        [National, .. regionalPokedexes.Select(ForPokedex)];

    /// <summary>
    /// Returns the label, which assistive technologies announce for the option.
    /// </summary>
    /// <returns>The localized label.</returns>
    public override string ToString() => Label;

    private static string GetLabel(RegionalPokedex pokedex) => pokedex switch
    {
        RegionalPokedex.Kanto => UiText.RegionKanto,
        RegionalPokedex.Hoenn or RegionalPokedex.UpdatedHoenn => UiText.RegionHoenn,
        RegionalPokedex.OriginalSinnoh or RegionalPokedex.ExtendedSinnoh => UiText.RegionSinnoh,
        RegionalPokedex.OriginalJohto or RegionalPokedex.UpdatedJohto => UiText.RegionJohto,
        RegionalPokedex.OriginalUnova or RegionalPokedex.UpdatedUnova => UiText.RegionUnova,
        RegionalPokedex.CentralKalos => UiText.RegionCentralKalos,
        RegionalPokedex.CoastalKalos => UiText.RegionCoastalKalos,
        RegionalPokedex.MountainKalos => UiText.RegionMountainKalos,
        RegionalPokedex.OriginalAlola or RegionalPokedex.UpdatedAlola => UiText.RegionAlola,
        RegionalPokedex.OriginalMelemele or RegionalPokedex.UpdatedMelemele => UiText.RegionMelemele,
        RegionalPokedex.OriginalAkala or RegionalPokedex.UpdatedAkala => UiText.RegionAkala,
        RegionalPokedex.OriginalUlaula or RegionalPokedex.UpdatedUlaula => UiText.RegionUlaula,
        RegionalPokedex.OriginalPoni or RegionalPokedex.UpdatedPoni => UiText.RegionPoni,
        _ => throw new ArgumentOutOfRangeException(nameof(pokedex), pokedex, "The regional Pokédex is not supported.")
    };
}
