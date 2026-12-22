using FullDex.Application;

namespace FullDex.Desktop;

/// <summary>
/// Reads a changed save again, retrying quietly while it can't be read.
/// </summary>
/// <remarks>
/// An emulator may still be writing the save when the change is reported, so a read that fails, for example because the
/// file is locked or reads as malformed, is retried after a delay instead of being reported as an error.
/// </remarks>
/// <param name="read">Reads the save once, and returns the outcome, or <see langword="null"/> when the file couldn't be opened.</param>
/// <param name="attempts">The number of reads before giving up.</param>
/// <param name="retryDelay">The wait between reads.</param>
internal sealed class SaveFileReloader(
    Func<CancellationToken, Task<SaveFileReadOutcome?>> read,
    int attempts,
    TimeSpan retryDelay)
{
    /// <summary>
    /// Reads the save until a read succeeds or the attempts run out.
    /// </summary>
    /// <param name="cancellationToken">The token used to stop retrying, for example when another save is opened.</param>
    /// <returns>The save as it was read, or <see langword="null"/> when every read failed.</returns>
    public async Task<SaveFileReadResult?> ReloadAsync(CancellationToken cancellationToken)
    {
        for (var attempt = 1; attempt <= attempts; attempt++)
        {
            if (await read(cancellationToken) is { Succeeded: true, Result: { } result })
            {
                return result;
            }

            if (attempt < attempts)
            {
                await Task.Delay(retryDelay, cancellationToken);
            }
        }

        return null;
    }
}
