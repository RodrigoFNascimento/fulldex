namespace FullDex.Infrastructure;

/// <summary>
/// Downloads PokéAPI resources once and keeps a reduced copy of each on disk, as the PokéAPI fair use policy asks.
/// </summary>
/// <param name="httpClient">The client used to call PokéAPI. Configure its timeout before passing it.</param>
/// <param name="cacheDirectory">The directory that stores the reduced resources.</param>
/// <param name="createException">Creates the exception thrown when a resource can't be retrieved.</param>
internal sealed class PokeApiResourceCache(HttpClient httpClient, string cacheDirectory, Func<string, Exception?, Exception> createException)
{
    /// <summary>
    /// Gets a resource from the disk cache, or downloads, reduces, and caches it.
    /// </summary>
    /// <typeparam name="T">The parsed resource.</typeparam>
    /// <param name="resource">The PokéAPI resource name, for example <c>move</c>.</param>
    /// <param name="id">The resource identifier.</param>
    /// <param name="reduce">Keeps only the fields FullDex uses from a response body.</param>
    /// <param name="parse">Parses and validates a reduced document, throwing when it's invalid.</param>
    /// <param name="isInvalid">Tells whether an exception thrown by <paramref name="parse"/> marks an invalid document.</param>
    /// <param name="cancellationToken">The token used to cancel the request.</param>
    /// <returns>The parsed resource.</returns>
    public async Task<T> GetAsync<T>(
        string resource,
        int id,
        Func<string, string> reduce,
        Func<string, T> parse,
        Func<Exception, bool> isInvalid,
        CancellationToken cancellationToken)
    {
        var cachePath = Path.Combine(cacheDirectory, $"{resource}-{id}.json");
        try
        {
            return parse(await File.ReadAllTextAsync(cachePath, cancellationToken).ConfigureAwait(false));
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException || isInvalid(exception))
        {
        }

        var reduced = reduce(await DownloadAsync($"{resource}/{id}/", cancellationToken).ConfigureAwait(false));
        var result = parse(reduced);
        await TryWriteAsync(cachePath, reduced, cancellationToken).ConfigureAwait(false);
        return result;
    }

    private async Task<string> DownloadAsync(string relativePath, CancellationToken cancellationToken)
    {
        try
        {
            return await httpClient
                .GetStringAsync(new Uri(PokeApiSpeciesDetailsProvider.ApiRoot, relativePath), cancellationToken)
                .ConfigureAwait(false);
        }
        catch (HttpRequestException exception)
        {
            throw createException("PokéAPI could not be reached.", exception);
        }
        catch (TaskCanceledException exception) when (!cancellationToken.IsCancellationRequested)
        {
            throw createException("PokéAPI did not respond in time.", exception);
        }
    }

    private async Task TryWriteAsync(string cachePath, string json, CancellationToken cancellationToken)
    {
        var temporaryPath = $"{cachePath}.{Guid.NewGuid():N}.tmp";
        try
        {
            Directory.CreateDirectory(cacheDirectory);
            await File.WriteAllTextAsync(temporaryPath, json, cancellationToken).ConfigureAwait(false);
            File.Move(temporaryPath, cachePath, overwrite: true);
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
