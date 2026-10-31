namespace FullDex.Application;

public sealed class SaveFileReader(ISaveFileParser parser)
{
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
            or NotSupportedException)
        {
            return SaveFileReadOutcome.Failure(GetUserMessage(exception));
        }
    }

    private static string GetUserMessage(Exception exception) => exception switch
    {
        NotSupportedException => "This save file format is not supported yet.",
        InvalidDataException => "The selected save file is invalid or malformed.",
        UnauthorizedAccessException => "The selected save file could not be accessed.",
        _ => "The selected save file could not be read."
    };
}