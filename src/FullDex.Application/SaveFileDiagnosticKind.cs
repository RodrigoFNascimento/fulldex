namespace FullDex.Application;

/// <summary>
/// Identifies the kind of diagnostic produced while reading a save file.
/// </summary>
public enum SaveFileDiagnosticKind
{
    /// <summary>
    /// Indicates that the save-file format is not supported.
    /// </summary>
    UnsupportedFormat,

    /// <summary>
    /// Indicates that the save-file contents are malformed or invalid.
    /// </summary>
    MalformedFile,

    /// <summary>
    /// Indicates that the save file could not be accessed.
    /// </summary>
    AccessDenied,

    /// <summary>
    /// Indicates that the save file could not be read.
    /// </summary>
    ReadFailure
}
