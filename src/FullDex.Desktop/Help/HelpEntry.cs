using FullDex.Desktop.Resources;

namespace FullDex.Desktop;

/// <summary>
/// Holds one short piece of help: what it's about, and the explanation.
/// </summary>
/// <param name="Title">The localized title.</param>
/// <param name="Text">The localized explanation.</param>
/// <param name="Marker">The Pokédex marker that the entry explains, or <see langword="null"/>.</param>
internal sealed record HelpEntry(string Title, string Text, SpeciesMarker? Marker = null)
{
    /// <summary>
    /// Creates the help on finding a save file, in the language of the app.
    /// </summary>
    /// <returns>The entries, in reading order.</returns>
    public static IReadOnlyList<HelpEntry> CreateSaveHelp() =>
    [
        new(UiText.SaveHelpWhatTitle, UiText.SaveHelpWhat),
        new(UiText.SaveHelpWhereTitle, UiText.SaveHelpWhere),
        new(UiText.SaveHelpNintendo3dsTitle, UiText.SaveHelpNintendo3ds),
        new(UiText.SaveHelpConsoleTitle, UiText.SaveHelpConsole),
        new(UiText.SaveHelpSafeTitle, UiText.SaveHelpSafe)
    ];
}
