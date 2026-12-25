namespace FullDex.Domain;

/// <summary>
/// Identifies how much experience a species needs to reach each level.
/// </summary>
public enum LevelingRate
{
    /// <summary>
    /// The Medium Fast rate, 1,000,000 experience points at level 100.
    /// </summary>
    MediumFast,

    /// <summary>
    /// The Erratic rate, 600,000 experience points at level 100.
    /// </summary>
    Erratic,

    /// <summary>
    /// The Fluctuating rate, 1,640,000 experience points at level 100.
    /// </summary>
    Fluctuating,

    /// <summary>
    /// The Medium Slow rate, 1,059,860 experience points at level 100.
    /// </summary>
    MediumSlow,

    /// <summary>
    /// The Fast rate, 800,000 experience points at level 100.
    /// </summary>
    Fast,

    /// <summary>
    /// The Slow rate, 1,250,000 experience points at level 100.
    /// </summary>
    Slow
}
