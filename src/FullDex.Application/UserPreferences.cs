namespace FullDex.Application;

/// <summary>
/// Contains the display options and recent saves that are remembered between launches.
/// </summary>
/// <param name="ShowUnseenSpecies">A value indicating whether the names and sprites of unseen species are shown.</param>
/// <param name="ShowAllSpeciesData">A value indicating whether species that aren't caught show their Pokédex entry and reference data.</param>
/// <param name="RecentSaves">The local paths of the saves opened most recently, the latest first, or <see langword="null"/> for none.</param>
public sealed record UserPreferences(
    bool ShowUnseenSpecies,
    bool ShowAllSpeciesData = false,
    IReadOnlyList<string>? RecentSaves = null)
{
    /// <summary>
    /// Gets the preferences used on first launch, or when saved preferences can't be read.
    /// </summary>
    public static UserPreferences Default { get; } = new(ShowUnseenSpecies: false, ShowAllSpeciesData: false);

    /// <summary>
    /// Gets the local paths of the saves opened most recently, the latest first.
    /// </summary>
    public IReadOnlyList<string> RecentSaves { get; init; } = RecentSaves ?? [];

    /// <summary>
    /// Determines whether two sets of preferences have the same options and the same recent saves in the same order.
    /// </summary>
    /// <param name="other">The preferences to compare with.</param>
    /// <returns><see langword="true"/> when the preferences are equal.</returns>
    public bool Equals(UserPreferences? other) =>
        other is not null
        && ShowUnseenSpecies == other.ShowUnseenSpecies
        && ShowAllSpeciesData == other.ShowAllSpeciesData
        && RecentSaves.SequenceEqual(other.RecentSaves, StringComparer.Ordinal);

    /// <summary>
    /// Gets a hash code that agrees with <see cref="Equals(UserPreferences?)"/>.
    /// </summary>
    /// <returns>The hash code.</returns>
    public override int GetHashCode() => HashCode.Combine(ShowUnseenSpecies, ShowAllSpeciesData, RecentSaves.Count);
}

/// <summary>
/// Loads and saves the user's display options between launches.
/// </summary>
/// <remarks>
/// Preferences are a convenience, so implementations don't fail when storage is unavailable:
/// <see cref="Load"/> returns <see cref="UserPreferences.Default"/> and <see cref="Save"/> leaves the stored preferences unchanged.
/// </remarks>
public interface IUserPreferencesStore
{
    /// <summary>
    /// Loads the saved preferences.
    /// </summary>
    /// <returns>The saved preferences, or <see cref="UserPreferences.Default"/> when none are saved or they can't be read.</returns>
    UserPreferences Load();

    /// <summary>
    /// Saves the preferences so the next launch uses them.
    /// </summary>
    /// <param name="preferences">The preferences to save.</param>
    void Save(UserPreferences preferences);
}
