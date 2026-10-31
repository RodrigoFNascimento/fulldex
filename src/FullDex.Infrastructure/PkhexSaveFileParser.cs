using FullDex.Application;

namespace FullDex.Infrastructure;

public sealed class PkhexSaveFileParser : ISaveFileParser
{
    public ValueTask<SaveFileReadResult> ParseAsync(
        Stream saveFile,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(saveFile);
        throw new NotSupportedException(
            "Save parsing is not implemented until a supported save format and fixture set are defined.");
    }
}
