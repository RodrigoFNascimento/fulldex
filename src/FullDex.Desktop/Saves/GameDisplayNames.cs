using System.Globalization;
using FullDex.Desktop.Resources;
using FullDex.Domain;

namespace FullDex.Desktop;

/// <summary>
/// Provides the localized names shown for the games that create saves.
/// </summary>
internal static class GameDisplayNames
{
    /// <summary>
    /// Gets the localized name of a game, for example "FireRed".
    /// </summary>
    /// <param name="game">The game.</param>
    /// <returns>The localized game name.</returns>
    public static string Get(SaveGame game) => UiText.Get($"Game{game}");

    /// <summary>
    /// Joins the names of several games, as "FireRed or LeafGreen" for a pair.
    /// </summary>
    /// <param name="games">The games.</param>
    /// <param name="culture">The culture used to format the names.</param>
    /// <returns>The joined game names.</returns>
    public static string Format(IReadOnlyList<SaveGame> games, CultureInfo culture) => games.Count == 2
        ? string.Format(culture, UiText.GameEitherFormat, Get(games[0]), Get(games[1]))
        : string.Join(UiText.ListSeparator, games.Select(Get));

    /// <summary>
    /// Describes the game of a save: the single game when it's known, both games of its family when the save doesn't
    /// record which one created it, or the platform when the game isn't known.
    /// </summary>
    /// <param name="kind">The save's platform.</param>
    /// <param name="family">The save's game family, if known.</param>
    /// <param name="game">The single game that created the save, if known.</param>
    /// <param name="culture">The culture used to format the names.</param>
    /// <returns>The game description, for example "FireRed or LeafGreen".</returns>
    public static string Describe(SaveFileKind kind, GameFamily? family, SaveGame? game, CultureInfo culture) => game is { } single
        ? Get(single)
        : family?.GetGames() is { Count: > 0 } games
            ? Format(games, culture)
            : PlatformDisplayNames.Get(kind);
}
