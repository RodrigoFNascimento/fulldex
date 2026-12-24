using System.Globalization;
using FullDex.Application;
using FullDex.Desktop.Resources;

namespace FullDex.Desktop;

/// <summary>
/// Describes the Pokédex entry shown in the info card of the selected species.
/// </summary>
/// <remarks>
/// As in the games, only caught species show their entry, unless the "Show all species data" option is on. Other species show placeholders.
/// </remarks>
internal sealed class SpeciesInfoViewModel
{
    private SpeciesInfoViewModel(
        string category,
        IReadOnlyList<PokemonTypeBadge> types,
        string heightText,
        string weightText,
        string description,
        bool isLoading = false,
        string accessibleText = "")
    {
        Category = category;
        Types = types;
        HeightText = heightText;
        WeightText = weightText;
        Description = description;
        IsLoading = isLoading;
        AccessibleText = accessibleText;
    }

    /// <summary>
    /// Gets the category, height, and weight as assistive technologies read them, or an empty string instead of placeholders.
    /// </summary>
    public string AccessibleText { get; }

    /// <summary>
    /// Gets the category, for example "Cruel Pokémon", or a placeholder.
    /// </summary>
    public string Category { get; }

    /// <summary>
    /// Gets the type badges, which are empty until the entry is known.
    /// </summary>
    public IReadOnlyList<PokemonTypeBadge> Types { get; }

    /// <summary>
    /// Gets the formatted height, or a placeholder.
    /// </summary>
    public string HeightText { get; }

    /// <summary>
    /// Gets the formatted weight, or a placeholder.
    /// </summary>
    public string WeightText { get; }

    /// <summary>
    /// Gets the Pokédex description, a loading or failure message, or an empty string.
    /// </summary>
    public string Description { get; }

    /// <summary>
    /// Gets a value indicating whether the entry is loading.
    /// </summary>
    public bool IsLoading { get; }

    /// <summary>
    /// Creates the placeholders shown for a species whose entry isn't shown.
    /// </summary>
    /// <param name="culture">The culture whose measurement system applies.</param>
    /// <returns>The placeholder entry.</returns>
    public static SpeciesInfoViewModel Unknown(CultureInfo culture) => new(
        UiText.UnknownSpeciesCategory,
        [],
        SpeciesMeasurements.UnknownHeight(culture),
        SpeciesMeasurements.UnknownWeight(culture),
        string.Empty);

    /// <summary>
    /// Creates the entry shown while a species' entry loads.
    /// </summary>
    /// <returns>The loading entry.</returns>
    public static SpeciesInfoViewModel Loading() => new(
        string.Empty,
        [],
        string.Empty,
        string.Empty,
        UiText.LoadingSpeciesDetails,
        isLoading: true);

    /// <summary>
    /// Creates the entry shown when a species' entry can't be loaded.
    /// </summary>
    /// <param name="culture">The culture whose measurement system applies.</param>
    /// <returns>The failure entry.</returns>
    public static SpeciesInfoViewModel Unavailable(CultureInfo culture) => new(
        UiText.UnknownSpeciesCategory,
        [],
        SpeciesMeasurements.UnknownHeight(culture),
        SpeciesMeasurements.UnknownWeight(culture),
        UiText.SpeciesDetailsUnavailable);

    /// <summary>
    /// Creates the entry shown for a species whose entry is shown.
    /// </summary>
    /// <param name="details">The species' Pokédex entry.</param>
    /// <param name="culture">The culture whose measurement system and number format apply.</param>
    /// <returns>The species entry.</returns>
    public static SpeciesInfoViewModel FromDetails(SpeciesDetails details, CultureInfo culture)
    {
        ArgumentNullException.ThrowIfNull(details);

        return new(
            details.Category,
            details.Types.Select(type => new PokemonTypeBadge(type)).ToArray(),
            SpeciesMeasurements.FormatHeight(details.HeightMeters, culture),
            SpeciesMeasurements.FormatWeight(details.WeightKilograms, culture),
            details.Description ?? string.Empty,
            accessibleText: $"{details.Category}.{SpokenText.SentenceSeparator}"
                + $"{UiText.HeightAccessibleName}: {SpeciesMeasurements.SpeakHeight(details.HeightMeters, culture)}.{SpokenText.SentenceSeparator}"
                + $"{UiText.WeightAccessibleName}: {SpeciesMeasurements.SpeakWeight(details.WeightKilograms, culture)}.");
    }
}
