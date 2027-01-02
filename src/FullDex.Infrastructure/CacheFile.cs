namespace FullDex.Infrastructure;

/// <summary>
/// Writes the files of the caches on disk.
/// </summary>
internal static class CacheFile
{
    /// <summary>
    /// Writes a file through a temporary one, so that a reader never sees part of it. A file that can't be written is
    /// left out, because it can be downloaded again.
    /// </summary>
    /// <param name="path">The full path of the file, whose directory is created when it doesn't exist.</param>
    /// <param name="content">The content of the file.</param>
    /// <returns>A task that completes when the file is written or left out.</returns>
    public static async Task TryWriteAsync(string path, byte[] content)
    {
        var temporaryPath = $"{path}.{Guid.NewGuid():N}.tmp";
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            // The download is done, so a cancellation doesn't stop the write and leave a temporary file behind.
            await File.WriteAllBytesAsync(temporaryPath, content, CancellationToken.None).ConfigureAwait(false);
            File.Move(temporaryPath, path, overwrite: true);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            try
            {
                File.Delete(temporaryPath);
            }
            catch (Exception deleteException) when (deleteException is IOException or UnauthorizedAccessException)
            {
            }
        }
    }
}
