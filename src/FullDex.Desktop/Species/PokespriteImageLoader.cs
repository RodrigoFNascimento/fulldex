using Avalonia.Media.Imaging;
using FullDex.Application;

namespace FullDex.Desktop;

/// <summary>
/// Loads external PokéSprite images for desktop display.
/// </summary>
/// <param name="spriteProvider">The provider of the image files, or <see langword="null"/> to show no sprites.</param>
internal sealed class PokespriteImageLoader(ISpriteProvider? spriteProvider = null)
{
    /// <summary>
    /// Gets and decodes a PokéSprite image.
    /// </summary>
    /// <param name="url">The external image URL.</param>
    /// <param name="cancellationToken">The token used to cancel the request.</param>
    /// <returns>The decoded bitmap, or <see langword="null"/> when the image cannot be loaded.</returns>
    public async Task<Bitmap?> LoadAsync(string? url, CancellationToken cancellationToken)
    {
        if (spriteProvider is null || string.IsNullOrWhiteSpace(url))
        {
            return null;
        }

        if (await spriteProvider.GetSpriteAsync(new Uri(url), cancellationToken) is not { } bytes)
        {
            return null;
        }

        try
        {
            await using var stream = new MemoryStream(bytes, writable: false);
            return new Bitmap(stream);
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