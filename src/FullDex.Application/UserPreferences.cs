using FullDex.Domain;

namespace FullDex.Application;

/// <summary>
/// Contains the display options, theme, interface size, update options, recent saves, and the saves added to the player's games that are remembered between launches.
/// </summary>
/// <param name="ShowUnseenSpecies">A value indicating whether the names and sprites of unseen species are shown.</param>
/// <param name="ShowAllSpeciesData">A value indicating whether species that aren't caught show their Pokédex entry and reference data.</param>
/// <param name="RecentSaves">The local paths of the saves opened most recently, the latest first, or <see langword="null"/> for none.</param>
/// <param name="SaveGames">
/// The game the player chose for each save that doesn't record its game, by <see cref="SaveIdentity.Key"/>, or
/// <see langword="null"/> for none.
/// </param>
/// <param name="Theme">The color theme of the interface.</param>
/// <param name="ShowSpeciesGrid">A value indicating whether the species show as a grid of tiles instead of a list.</param>
/// <param name="CollectionSaves">The local paths of the saves the player added to their games, in the order they were added, or <see langword="null"/> for none.</param>
/// <param name="CheckForUpdatesOnStartup">A value indicating whether FullDex checks for a newer version each time it starts.</param>
/// <param name="SkippedVersion">The newer version the player chose not to be told about, or <see langword="null"/> for none.</param>
/// <param name="InterfaceSize">How large the interface is shown.</param>
/// <param name="ShowAllMyGames">A value indicating whether All my games was shown last, instead of a single save.</param>
public sealed record UserPreferences(
    bool ShowUnseenSpecies,
    bool ShowAllSpeciesData = false,
    IReadOnlyList<string>? RecentSaves = null,
    IReadOnlyDictionary<string, SaveGame>? SaveGames = null,
    AppTheme Theme = AppTheme.System,
    bool ShowSpeciesGrid = false,
    IReadOnlyList<string>? CollectionSaves = null,
    bool CheckForUpdatesOnStartup = true,
    string? SkippedVersion = null,
    InterfaceSize InterfaceSize = InterfaceSize.Normal,
    bool ShowAllMyGames = false)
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
    /// Gets the game the player chose for each save that doesn't record its game, by <see cref="SaveIdentity.Key"/>.
    /// </summary>
    public IReadOnlyDictionary<string, SaveGame> SaveGames { get; init; } = SaveGames ?? new Dictionary<string, SaveGame>();

    /// <summary>
    /// Gets the local paths of the saves the player added to their games, in the order they were added.
    /// </summary>
    public IReadOnlyList<string> CollectionSaves { get; init; } = CollectionSaves ?? [];

    /// <summary>
    /// Determines whether two sets of preferences have the same options, theme, interface size, species view, and skipped version, the same kind of view shown last, the same recent saves and
    /// added saves in the same order, and the same chosen games.
    /// </summary>
    /// <param name="other">The preferences to compare with.</param>
    /// <returns><see langword="true"/> when the preferences are equal.</returns>
    public bool Equals(UserPreferences? other) =>
        other is not null
        && ShowUnseenSpecies == other.ShowUnseenSpecies
        && ShowAllSpeciesData == other.ShowAllSpeciesData
        && Theme == other.Theme
        && ShowSpeciesGrid == other.ShowSpeciesGrid
        && CheckForUpdatesOnStartup == other.CheckForUpdatesOnStartup
        && SkippedVersion == other.SkippedVersion
        && InterfaceSize == other.InterfaceSize
        && ShowAllMyGames == other.ShowAllMyGames
        && RecentSaves.SequenceEqual(other.RecentSaves, StringComparer.Ordinal)
        && CollectionSaves.SequenceEqual(other.CollectionSaves, StringComparer.Ordinal)
        && SaveGames.Count == other.SaveGames.Count
        && SaveGames.All(entry => other.SaveGames.TryGetValue(entry.Key, out var game) && game == entry.Value);

    /// <summary>
    /// Gets a hash code that agrees with <see cref="Equals(UserPreferences?)"/>.
    /// </summary>
    /// <returns>The hash code.</returns>
    public override int GetHashCode() => HashCode.Combine(ShowUnseenSpecies, ShowAllSpeciesData, Theme, ShowSpeciesGrid, RecentSaves.Count);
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
