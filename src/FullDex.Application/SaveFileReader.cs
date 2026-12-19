namespace FullDex.Application;

/// <summary>
/// Reads save files and classifies the read failures it expects.
/// </summary>
public sealed class SaveFileReader(ISaveFileParser parser)
{
    /// <summary>
    /// Reads and parses a save file asynchronously.
    /// </summary>
    /// <param name="saveFile">The stream containing the save file.</param>
    /// <param name="cancellationToken">The token used to cancel the read.</param>
    /// <returns>The result of reading the save file.</returns>
    public async ValueTask<SaveFileReadOutcome> ReadAsync(
        Stream saveFile,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(saveFile);

        try
        {
            var result = await parser.ParseAsync(saveFile, cancellationToken);
            return SaveFileReadOutcome.Success(result);
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception exception) when (exception is IOException
            or UnauthorizedAccessException
            or InvalidDataException
            or ReferenceDataValidationException
            or NotSupportedException)
        {
            return SaveFileReadOutcome.Failure(GetDiagnosticKind(exception));
        }
    }

    private static SaveFileDiagnosticKind GetDiagnosticKind(Exception exception) => exception switch
    {
        NotSupportedException => SaveFileDiagnosticKind.UnsupportedFormat,
        InvalidDataException or ReferenceDataValidationException => SaveFileDiagnosticKind.MalformedFile,
        UnauthorizedAccessException => SaveFileDiagnosticKind.AccessDenied,
        _ => SaveFileDiagnosticKind.ReadFailure
    };
}