namespace FullDex.Desktop;

/// <summary>
/// Pairs a value of a species list filter or sort order with its localized label.
/// </summary>
/// <typeparam name="T">The type of the value.</typeparam>
/// <param name="Value">The value applied when the option is selected.</param>
/// <param name="Label">The localized label shown for the option.</param>
internal sealed record SpeciesListOption<T>(T Value, string Label)
{
    /// <summary>
    /// Returns the label, which the drop-down shows and assistive technologies announce for the option.
    /// </summary>
    /// <returns>The localized label.</returns>
    public override string ToString() => Label;
}

/// <summary>
/// Identifies a filter that the list toolbar adds as a removable chip.
/// </summary>
internal enum SpeciesFilterChip
{
    /// <summary>
    /// The type the listed species must have.
    /// </summary>
    Type,

    /// <summary>
    /// The generation that introduced the listed species.
    /// </summary>
    Generation,

    /// <summary>
    /// The move the listed species must learn.
    /// </summary>
    Move,

    /// <summary>
    /// The ability the listed species must be able to have.
    /// </summary>
    Ability
}

/// <summary>
/// Identifies the order of the species list.
/// </summary>
internal enum SpeciesSortOrder
{
    /// <summary>
    /// The order of the Pokédex being shown.
    /// </summary>
    Number,

    /// <summary>
    /// Grouped by primary type, then by secondary type, in type order.
    /// </summary>
    Type,

    /// <summary>
    /// Grouped by the generation that introduced each species.
    /// </summary>
    Generation
}
