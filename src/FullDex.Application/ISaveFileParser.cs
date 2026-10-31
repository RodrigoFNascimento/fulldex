namespace FullDex.Application;

public interface ISaveFileParser
{
    ValueTask<SaveFileReadResult> ParseAsync(
        Stream saveFile,
        CancellationToken cancellationToken = default);
}
