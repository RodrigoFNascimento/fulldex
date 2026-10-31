namespace FullDex.Application;

/// <summary>
/// Defines a parser that converts a supported save file into application data.
/// </summary>
public interface ISaveFileParser
{
    /// <summary>
    /// Parses a save file asynchronously.
    /// </summary>
    /// <param name="saveFile">The stream containing the save file.</param>
    /// <param name="cancellationToken">The token used to cancel parsing.</param>
    /// <returns>The parsed save-file result.</returns>
    ValueTask<SaveFileReadResult> ParseAsync(
        Stream saveFile,
        CancellationToken cancellationToken = default);
}
