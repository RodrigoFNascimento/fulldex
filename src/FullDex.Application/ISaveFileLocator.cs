namespace FullDex.Application;

/// <summary>
/// Finds files that may be saves in the folders where common emulators keep them.
/// </summary>
public interface ISaveFileLocator
{
    /// <summary>
    /// Finds the files that may be saves, without reading them.
    /// </summary>
    /// <param name="cancellationToken">The token used to cancel the search.</param>
    /// <returns>The candidate files, the most recently written first.</returns>
    IReadOnlyList<SaveFileCandidate> FindCandidates(CancellationToken cancellationToken = default);
}

/// <summary>
/// Describes a file that may be a save, found in an emulator's save folder.
/// </summary>
/// <param name="Path">The file's local path.</param>
/// <param name="Emulator">The name of the emulator whose folder holds the file, such as "RetroArch".</param>
/// <param name="LastWriteTimeUtc">When the file was last written, in UTC.</param>
public sealed record SaveFileCandidate(string Path, string Emulator, DateTime LastWriteTimeUtc);
