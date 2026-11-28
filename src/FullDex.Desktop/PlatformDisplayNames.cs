using FullDex.Desktop.Resources;
using FullDex.Domain;

namespace FullDex.Desktop;

/// <summary>
/// Provides the localized names shown for save-file platforms.
/// </summary>
internal static class PlatformDisplayNames
{
    /// <summary>
    /// Gets the readable, localized name of a save-file platform, for example "Nintendo DS".
    /// </summary>
    /// <param name="kind">The save-file platform.</param>
    /// <returns>The localized platform name.</returns>
    public static string Get(SaveFileKind kind) => kind switch
    {
        SaveFileKind.GameBoy => UiText.PlatformGameBoy,
        SaveFileKind.GameBoyColor => UiText.PlatformGameBoyColor,
        SaveFileKind.GameBoyAdvance => UiText.PlatformGameBoyAdvance,
        SaveFileKind.NintendoDs => UiText.PlatformNintendoDs,
        SaveFileKind.Nintendo3ds => UiText.PlatformNintendo3ds,
        _ => UiText.PlatformUnknown
    };
}
