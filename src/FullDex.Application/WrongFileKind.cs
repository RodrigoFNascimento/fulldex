namespace FullDex.Application;

/// <summary>
/// Identifies the files that players often mistake for a save file.
/// </summary>
public enum WrongFileKind
{
    /// <summary>The game itself, also called a ROM.</summary>
    Game,

    /// <summary>A save state, which an emulator makes from its own menu in a format of its own.</summary>
    SaveState,

    /// <summary>A save in DeSmuME's own format, which DeSmuME can export as a plain save.</summary>
    DeSmuMESave,

    /// <summary>A compressed file, which may hold a save.</summary>
    Archive
}

/// <summary>
/// Recognizes the files that players often mistake for a save file.
/// </summary>
public static class WrongFileKinds
{
    /// <summary>
    /// Guesses from a file's name what it is. Use it only to explain why a file couldn't be read as a save, because a
    /// name proves nothing about the contents.
    /// </summary>
    /// <param name="fileName">The file's name.</param>
    /// <returns>The kind of file, or <see langword="null"/> when the name doesn't tell.</returns>
    public static WrongFileKind? Guess(string fileName)
    {
        ArgumentNullException.ThrowIfNull(fileName);

        var extension = Path.GetExtension(fileName).ToLowerInvariant();
        return extension switch
        {
            ".gb" or ".gbc" or ".gba" or ".nds" or ".3ds" or ".cci" or ".cia" or ".cxi" => WrongFileKind.Game,
            ".dsv" => WrongFileKind.DeSmuMESave,
            ".zip" or ".7z" or ".rar" => WrongFileKind.Archive,
            // VisualBoyAdvance, DeSmuME, melonDS, and Citra.
            ".sgm" or ".dst" or ".mln" or ".cst" => WrongFileKind.SaveState,
            // RetroArch numbers its slots, as in .state1, and adds .auto to the automatic one.
            ".auto" when fileName.EndsWith(".state.auto", StringComparison.OrdinalIgnoreCase) => WrongFileKind.SaveState,
            _ when HasSlot(extension, ".state") || extension == ".state" => WrongFileKind.SaveState,
            // mGBA, DeSmuME, and melonDS.
            _ when HasSlot(extension, ".ss") || HasSlot(extension, ".ds") || HasSlot(extension, ".ml") => WrongFileKind.SaveState,
            _ => null
        };
    }

    private static bool HasSlot(string extension, string prefix) =>
        extension.Length > prefix.Length
        && extension.StartsWith(prefix, StringComparison.Ordinal)
        && extension.AsSpan(prefix.Length).IndexOfAnyExceptInRange('0', '9') < 0;
}
