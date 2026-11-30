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

    /// <summary>
    /// Gets the platform's short name, for example "GBA", as printed on the welcome screen's cartridge labels.
    /// </summary>
    /// <param name="kind">The save-file platform.</param>
    /// <returns>The short platform name, the same in every language, or "?" when the platform is unknown.</returns>
    public static string GetShort(SaveFileKind kind) => kind switch
    {
        SaveFileKind.GameBoy => "GB",
        SaveFileKind.GameBoyColor => "GBC",
        SaveFileKind.GameBoyAdvance => "GBA",
        SaveFileKind.NintendoDs => "NDS",
        SaveFileKind.Nintendo3ds => "3DS",
        _ => "?"
    };
}
