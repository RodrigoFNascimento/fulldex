using System.Net;
using System.Text;
using FullDex.Application;
using Xunit;

namespace FullDex.Infrastructure.Tests.Integration;

/// <summary>
/// Verifies retrieval, language selection, and caching of PokéAPI game object names.
/// </summary>
public sealed class PokeApiGameTextProviderTests : IDisposable
{
    private const string AbilityJson = """
        {
          "id": 65,
          "name": "overgrow",
          "names": [
            { "name": "Overgrow", "language": { "name": "en" } },
            { "name": "Espesura", "language": { "name": "es" } }
          ],
          "pokemon": [ { "pokemon": { "name": "bulbasaur" } } ]
        }
        """;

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
    /// Verifies that the ability name uses the preferred language.
    /// </summary>
    [Fact]
    public async Task Returns_ability_name_in_preferred_language()
    {
        // Arrange
        var handler = new StubHandler(AbilityJson);
        var provider = new PokeApiGameTextProvider(new HttpClient(handler), cacheDirectory);

        // Act
        var name = await provider.GetAbilityNameAsync(65, "es", TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal("Espesura", name);
        Assert.Equal(["https://pokeapi.co/api/v2/ability/65/"], handler.RequestedUris.Select(uri => uri.ToString()));
    }

    /// <summary>
    /// Verifies that English is used when the preferred language has no name.
    /// </summary>
    [Fact]
    public async Task Falls_back_to_english_when_the_preferred_language_has_no_name()
    {
        // Arrange
        var provider = new PokeApiGameTextProvider(new HttpClient(new StubHandler(AbilityJson)), cacheDirectory);

        // Act
        var name = await provider.GetAbilityNameAsync(65, "fr", TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal("Overgrow", name);
    }

    /// <summary>
    /// Verifies that a cached name is reused by a new provider without a request.
    /// </summary>
    [Fact]
    public async Task Reuses_disk_cache_without_request()
    {
        // Arrange
        var first = new PokeApiGameTextProvider(new HttpClient(new StubHandler(AbilityJson)), cacheDirectory);
        await first.GetAbilityNameAsync(65, "en", TestContext.Current.CancellationToken);
        var handler = new StubHandler(AbilityJson);
        var second = new PokeApiGameTextProvider(new HttpClient(handler), cacheDirectory);

        // Act
        var name = await second.GetAbilityNameAsync(65, "en", TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal("Overgrow", name);
        Assert.Empty(handler.RequestedUris);
        Assert.DoesNotContain("bulbasaur", await File.ReadAllTextAsync(Path.Combine(cacheDirectory, "ability-65.json"), TestContext.Current.CancellationToken), StringComparison.Ordinal);
    }

    /// <summary>
    /// Verifies that a failed request is reported as unavailable text.
    /// </summary>
    [Fact]
    public async Task Failed_request_throws_unavailable()
    {
        // Arrange
        var provider = new PokeApiGameTextProvider(new HttpClient(new StubHandler(AbilityJson, HttpStatusCode.InternalServerError)), cacheDirectory);

        // Act
        var exception = await Record.ExceptionAsync(() => provider.GetAbilityNameAsync(65, "en", TestContext.Current.CancellationToken).AsTask());

        // Assert
        Assert.IsType<GameTextUnavailableException>(exception);
    }

    /// <summary>
    /// Verifies that a response for another resource is rejected.
    /// </summary>
    [Fact]
    public async Task Response_for_another_ability_throws_unavailable()
    {
        // Arrange
        var provider = new PokeApiGameTextProvider(new HttpClient(new StubHandler(AbilityJson)), cacheDirectory);

        // Act
        var exception = await Record.ExceptionAsync(() => provider.GetAbilityNameAsync(34, "en", TestContext.Current.CancellationToken).AsTask());

        // Assert
        Assert.IsType<GameTextUnavailableException>(exception);
    }

    private sealed class StubHandler(string body, HttpStatusCode statusCode = HttpStatusCode.OK) : HttpMessageHandler
    {
        public List<Uri> RequestedUris { get; } = [];

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            RequestedUris.Add(request.RequestUri!);
            return Task.FromResult(new HttpResponseMessage(statusCode)
            {
                Content = new StringContent(statusCode == HttpStatusCode.OK ? body : string.Empty, Encoding.UTF8, "application/json")
            });
        }
    }
}
