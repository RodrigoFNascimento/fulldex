using System.Net;
using Xunit;

namespace FullDex.Infrastructure.Tests.Integration;

/// <summary>
/// Verifies retrieval and caching of PokéSprite images.
/// </summary>
public sealed class PokespriteProviderTests : IDisposable
{
    private static readonly Uri RegularUrl = new("https://example.test/pokemon-gen8/regular/bulbasaur.png");
    private static readonly Uri ShinyUrl = new("https://example.test/pokemon-gen8/shiny/bulbasaur.png");

    private readonly string cacheDirectory = Path.Combine(Path.GetTempPath(), "FullDexTests", Guid.NewGuid().ToString("N"));

    /// <summary>
    /// Removes the temporary cache directory.
    /// </summary>
    public void Dispose()
    {
        if (Directory.Exists(cacheDirectory))
        {
            Directory.Delete(cacheDirectory, recursive: true);
        }
    }

    /// <summary>
    /// Verifies that a downloaded sprite is reused by a new provider when there's no connection.
    /// </summary>
    [Fact]
    public async Task Returns_a_downloaded_sprite_without_a_connection()
    {
        // Arrange
        var sprite = CreatePng(1);
        await CreateProvider(new StubHandler(_ => sprite)).GetSpriteAsync(RegularUrl, TestContext.Current.CancellationToken);
        var offline = new StubHandler(_ => throw new HttpRequestException());

        // Act
        var result = await CreateProvider(offline).GetSpriteAsync(RegularUrl, TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(sprite, result);
        Assert.Equal(0, offline.Requests);
    }

    /// <summary>
    /// Verifies that the regular and the shiny sprite of a species, which share a file name, are kept apart.
    /// </summary>
    [Fact]
    public async Task Keeps_the_regular_and_the_shiny_sprite_apart()
    {
        // Arrange
        var regular = CreatePng(1);
        var shiny = CreatePng(2);
        var provider = CreateProvider(new StubHandler(url => url == ShinyUrl ? shiny : regular));
        await provider.GetSpriteAsync(RegularUrl, TestContext.Current.CancellationToken);
        await provider.GetSpriteAsync(ShinyUrl, TestContext.Current.CancellationToken);

        // Act
        var cachedRegular = await provider.GetSpriteAsync(RegularUrl, TestContext.Current.CancellationToken);
        var cachedShiny = await provider.GetSpriteAsync(ShinyUrl, TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(regular, cachedRegular);
        Assert.Equal(shiny, cachedShiny);
    }

    /// <summary>
    /// Verifies that a web page sent in place of a sprite, as a network's sign-in page is, isn't kept.
    /// </summary>
    [Fact]
    public async Task Does_not_keep_an_answer_that_is_not_an_image()
    {
        // Arrange
        var provider = CreateProvider(new StubHandler(_ => "<html></html>"u8.ToArray()));

        // Act
        var result = await provider.GetSpriteAsync(RegularUrl, TestContext.Current.CancellationToken);

        // Assert
        Assert.Null(result);
        Assert.False(Directory.Exists(cacheDirectory));
    }

    /// <summary>
    /// Verifies that a sprite whose file on disk is cut off is downloaded again and replaced.
    /// </summary>
    [Fact]
    public async Task Downloads_a_sprite_again_when_its_file_is_damaged()
    {
        // Arrange
        var sprite = CreatePng(1);
        var provider = CreateProvider(new StubHandler(_ => sprite));
        await provider.GetSpriteAsync(RegularUrl, TestContext.Current.CancellationToken);
        var file = Assert.Single(Directory.GetFiles(cacheDirectory));
        await File.WriteAllBytesAsync(file, sprite[..^4], TestContext.Current.CancellationToken);

        // Act
        var result = await provider.GetSpriteAsync(RegularUrl, TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(sprite, result);
        Assert.Equal(sprite, await File.ReadAllBytesAsync(file, TestContext.Current.CancellationToken));
    }

    /// <summary>
    /// Verifies that a sprite is still returned when the cache can't be written.
    /// </summary>
    [Fact]
    public async Task Returns_the_sprite_when_it_cannot_be_kept()
    {
        // Arrange
        Directory.CreateDirectory(cacheDirectory);
        var blocked = Path.Combine(cacheDirectory, "file");
        await File.WriteAllTextAsync(blocked, string.Empty, TestContext.Current.CancellationToken);
        var sprite = CreatePng(1);
        var provider = new PokespriteProvider(new HttpClient(new StubHandler(_ => sprite)), blocked);

        // Act
        var result = await provider.GetSpriteAsync(RegularUrl, TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(sprite, result);
    }

    /// <summary>
    /// Verifies that a sprite that was never downloaded is missing, rather than an error, when there's no connection.
    /// </summary>
    [Fact]
    public async Task Returns_null_when_a_new_sprite_cannot_be_downloaded()
    {
        // Arrange
        var provider = CreateProvider(new StubHandler(_ => throw new HttpRequestException()));

        // Act
        var result = await provider.GetSpriteAsync(RegularUrl, TestContext.Current.CancellationToken);

        // Assert
        Assert.Null(result);
    }

    private PokespriteProvider CreateProvider(HttpMessageHandler handler) => new(new HttpClient(handler), cacheDirectory);

    // Only the start and the end of a PNG file, with a byte between them that tells two sprites apart.
    private static byte[] CreatePng(byte content) =>
        [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, content, 0, 0, 0, 0, 0x49, 0x45, 0x4E, 0x44, 0xAE, 0x42, 0x60, 0x82];

    private sealed class StubHandler(Func<Uri, byte[]> getBody) : HttpMessageHandler
    {
        public int Requests { get; private set; }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Requests++;
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new ByteArrayContent(getBody(request.RequestUri!))
            });
        }
    }
}
