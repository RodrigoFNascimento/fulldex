namespace FullDex.Desktop;

/// <summary>
/// Exposes the seen and caught state that the species progress marker draws.
/// </summary>
internal interface ISpeciesProgressMarker
{
    /// <summary>
    /// Gets a value indicating whether the species has been caught.
    /// </summary>
    bool IsCaught { get; }

    /// <summary>
    /// Gets a value indicating whether the species has been seen but not caught.
    /// </summary>
    bool IsSeenOnly { get; }

    /// <summary>
    /// Gets a value indicating whether the species has not been seen.
    /// </summary>
    bool IsNotSeen { get; }
}
