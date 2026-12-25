namespace FullDex.Desktop;

/// <summary>
/// Limits the species list to one progress state.
/// </summary>
internal enum SpeciesStateFilter
{
    /// <summary>
    /// Shows every species.
    /// </summary>
    All,

    /// <summary>
    /// Shows caught species.
    /// </summary>
    Caught,

    /// <summary>
    /// Shows species that have been seen but not caught.
    /// </summary>
    Seen,

    /// <summary>
    /// Shows species that have not been seen.
    /// </summary>
    NotSeen
}
