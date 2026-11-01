using Avalonia.Media.Imaging;

namespace FullDex.Desktop;

/// <summary>
/// Downloads external PokéSprite images for desktop display.
/// </summary>
internal sealed class PokespriteImageLoader
{
    private static readonly HttpClient HttpClient = new()
    {
        Timeout = TimeSpan.FromSeconds(10)
    };

    /// <summary>
    /// Downloads and decodes a PokéSprite image.
    /// </summary>
    /// <param name="url">The external image URL.</param>
    /// <param name="cancellationToken">The token used to cancel the download.</param>
    /// <returns>The decoded bitmap, or <see langword="null"/> when the image cannot be loaded.</returns>
    public async Task<Bitmap?> LoadAsync(string? url, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(url))
        {
            return null;
        }

        try
        {
            var bytes = await HttpClient.GetByteArrayAsync(url, cancellationToken);
            await using var stream = new MemoryStream(bytes, writable: false);
            return new Bitmap(stream);
        }
        catch (HttpRequestException)
        {
            return null;
        }
        catch (TaskCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            return null;
        }
        catch (ArgumentException)
        {
            return null;
        }
        catch (InvalidDataException)
        {
            return null;
        }
    }
}