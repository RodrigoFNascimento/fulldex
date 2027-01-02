using FullDex.Application;

namespace FullDex.Infrastructure;

/// <summary>
/// Downloads PokéSprite images once and keeps them on disk, so that they show without a connection afterwards.
/// </summary>
/// <remarks>
/// Each sprite is one file, named after its folder and file in PokéSprite, such as <c>shiny-bulbasaur.png</c>, and
/// reused without expiry. Delete the cache directory to refresh them.
/// </remarks>
public sealed class PokespriteProvider : ISpriteProvider
{
    private readonly HttpClient httpClient;
    private readonly string cacheDirectory;

    /// <summary>
    /// Initializes a new instance of the <see cref="PokespriteProvider"/> class.
    /// </summary>
    /// <param name="httpClient">The client used to download sprites. Configure its timeout before passing it.</param>
    /// <param name="cacheDirectory">The directory that stores the sprites.</param>
    public PokespriteProvider(HttpClient httpClient, string cacheDirectory)
    {
        ArgumentNullException.ThrowIfNull(httpClient);
        ArgumentException.ThrowIfNullOrWhiteSpace(cacheDirectory);
        this.httpClient = httpClient;
        this.cacheDirectory = cacheDirectory;
    }

    private static ReadOnlySpan<byte> PngStart => [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A];

    // The empty IEND chunk that ends every PNG file.
    private static ReadOnlySpan<byte> PngEnd => [0x00, 0x00, 0x00, 0x00, 0x49, 0x45, 0x4E, 0x44, 0xAE, 0x42, 0x60, 0x82];

    /// <inheritdoc />
    public async Task<byte[]?> GetSpriteAsync(Uri url, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(url);

        // The regular and the shiny sprite of a species have the same file name in different folders.
        var cachePath = Path.Combine(cacheDirectory, string.Join('-', url.AbsolutePath.Split('/')[^2..]));
        try
        {
            var cached = await File.ReadAllBytesAsync(cachePath, cancellationToken).ConfigureAwait(false);
            if (IsPng(cached))
            {
                return cached;
            }
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
        }

        try
        {
            var sprite = await httpClient.GetByteArrayAsync(url, cancellationToken).ConfigureAwait(false);
            // A network that asks the player to sign in first can answer with a web page, which mustn't be kept.
            if (!IsPng(sprite))
            {
                return null;
            }

            await CacheFile.TryWriteAsync(cachePath, sprite).ConfigureAwait(false);
            return sprite;
        }
        catch (HttpRequestException)
        {
            return null;
        }
        catch (TaskCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            return null;
        }
    }

    private static bool IsPng(ReadOnlySpan<byte> file) => file.StartsWith(PngStart) && file.EndsWith(PngEnd);
}
