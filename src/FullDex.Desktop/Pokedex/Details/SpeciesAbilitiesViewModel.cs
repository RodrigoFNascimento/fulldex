using FullDex.Application;
using FullDex.Desktop.Resources;

namespace FullDex.Desktop;

/// <summary>
/// Describes the abilities shown in the Info tab of the selected species.
/// </summary>
internal sealed class SpeciesAbilitiesViewModel
{
    private SpeciesAbilitiesViewModel(IReadOnlyList<SpeciesDataRow> rows, bool isLoading)
    {
        Rows = rows;
        IsLoading = isLoading;
    }

    /// <summary>
    /// Gets the regular abilities row, followed by the hidden ability row when the species has one in the save's game.
    /// </summary>
    public IReadOnlyList<SpeciesDataRow> Rows { get; }

    /// <summary>
    /// Gets a value indicating whether the ability names are loading.
    /// </summary>
    public bool IsLoading { get; }

    /// <summary>
    /// Creates the rows shown while the ability names load.
    /// </summary>
    /// <param name="abilities">The species' abilities in the save's game.</param>
    /// <returns>The loading rows.</returns>
    public static SpeciesAbilitiesViewModel Loading(SpeciesAbilities abilities) =>
        Create(abilities, _ => UiText.LoadingValue, isLoading: true);

    /// <summary>
    /// Creates the rows shown when the ability names can't be loaded.
    /// </summary>
    /// <param name="abilities">The species' abilities in the save's game.</param>
    /// <returns>The failure rows.</returns>
    public static SpeciesAbilitiesViewModel Unavailable(SpeciesAbilities abilities) =>
        Create(abilities, _ => UiText.NameUnavailable, isLoading: false);

    /// <summary>
    /// Creates the rows that name the species' abilities.
    /// </summary>
    /// <param name="abilities">The species' abilities in the save's game.</param>
    /// <param name="names">The localized name of each ability identifier.</param>
    /// <returns>The ability rows.</returns>
    public static SpeciesAbilitiesViewModel FromNames(SpeciesAbilities abilities, IReadOnlyDictionary<int, string> names)
    {
        ArgumentNullException.ThrowIfNull(names);
        return Create(abilities, abilityId => names[abilityId], isLoading: false);
    }

    private static SpeciesAbilitiesViewModel Create(SpeciesAbilities abilities, Func<int, string> name, bool isLoading)
    {
        ArgumentNullException.ThrowIfNull(abilities);

        // Two names that fail to load show one placeholder, not the same placeholder twice.
        var regularNames = abilities.Regular.Select(name).Distinct().ToArray();
        var rows = new List<SpeciesDataRow>
        {
            new(abilities.Regular.Count > 1 ? UiText.AbilitiesLabel : UiText.AbilityLabel, string.Join(" / ", regularNames))
        };
        if (abilities.HiddenAbilityId is { } hidden)
        {
            rows.Add(new(UiText.HiddenAbilityLabel, name(hidden)));
        }

        return new(rows, isLoading);
    }
}
