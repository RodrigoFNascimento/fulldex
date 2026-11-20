namespace FullDex.Application;

/// <summary>
/// Contains the display options that are remembered between launches.
/// </summary>
/// <param name="ShowUnseenSpecies">A value indicating whether the names and sprites of unseen species are shown.</param>
public sealed record UserPreferences(bool ShowUnseenSpecies)
{
    /// <summary>
    /// Gets the preferences used on first launch, or when saved preferences can't be read.
    /// </summary>
    public static UserPreferences Default { get; } = new(ShowUnseenSpecies: false);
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
