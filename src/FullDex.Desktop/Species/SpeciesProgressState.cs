namespace FullDex.Desktop;

/// <summary>
/// Describes how far a species has progressed in the loaded Pokédex.
/// </summary>
internal enum SpeciesProgressState
{
    /// <summary>
    /// The species has not been seen.
    /// </summary>
    NotSeen,

    /// <summary>
    /// The species has been seen but not caught.
    /// </summary>
    Seen,

    /// <summary>
    /// The species has been caught.
    /// </summary>
    Caught
}
