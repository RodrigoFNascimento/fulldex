namespace FullDex.Desktop;

/// <summary>
/// Represents the display state of one species in the Pokédex.
/// </summary>
internal sealed class SpeciesStateViewModel
{
    /// <summary>
    /// Initializes a new instance of the <see cref="SpeciesStateViewModel"/> class.
    /// </summary>
    /// <param name="speciesId">The stable species identifier.</param>
    /// <param name="name">The display name for the species.</param>
    /// <param name="state">The progress state for the species.</param>
    public SpeciesStateViewModel(int speciesId, string name, string state)
    {
        SpeciesId = speciesId;
        Name = name;
        State = state;
    }

    /// <summary>
    /// Gets the stable species identifier.
    /// </summary>
    public int SpeciesId { get; }

    /// <summary>
    /// Gets the display name for the species.
    /// </summary>
    public string Name { get; }

    /// <summary>
    /// Gets the progress state for the species.
    /// </summary>
    public string State { get; }
}
