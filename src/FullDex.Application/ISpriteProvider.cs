namespace FullDex.Application;

/// <summary>
/// Retrieves the image files of externally hosted sprites.
/// </summary>
public interface ISpriteProvider
{
    /// <summary>
    /// Gets the image file of a sprite.
    /// </summary>
    /// <param name="url">The external address of the sprite.</param>
    /// <param name="cancellationToken">The token used to cancel the request.</param>
    /// <returns>The bytes of the image file, or <see langword="null"/> when it can't be retrieved.</returns>
    Task<byte[]?> GetSpriteAsync(Uri url, CancellationToken cancellationToken = default);
}
