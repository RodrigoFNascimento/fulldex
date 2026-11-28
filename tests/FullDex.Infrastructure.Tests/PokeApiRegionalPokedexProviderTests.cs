using System.Net;
using System.Text;
using FullDex.Application;
using FullDex.Domain;
using Xunit;

namespace FullDex.Infrastructure.Tests;

/// <summary>
/// Verifies retrieval, validation, and caching of PokéAPI regional Pokédex numbering.
/// </summary>
public sealed class PokeApiRegionalPokedexProviderTests : IDisposable
{
    private const string UnovaJson = """
        {
          "name": "updated-unova",
          "pokemon_entries": [
            { "entry_number": 1, "pokemon_species": { "name": "snivy", "url": "https://pokeapi.co/api/v2/pokemon-species/495/" } },
            { "entry_number": 0, "pokemon_species": { "name": "victini", "url": "https://pokeapi.co/api/v2/pokemon-species/494/" } }
          ]
        }
        """;

    private readonly string cacheDirectory = Path.Combine(Path.GetTempPath(), "FullDexTests", Guid.NewGuid().ToString("N"));

    /// <summary>Removes the temporary cache directory.</summary>
    public void Dispose()
    {
        if (Directory.Exists(cacheDirectory))
        {
            Directory.Delete(cacheDirectory, recursive: true);
        }
    }

    /// <summary>Verifies that a response is parsed into entries ordered by regional number.</summary>
    [Fact]
    public async Task Returns_entries_ordered_by_regional_number()
    {
        // Arrange
        var handler = new StubHandler(HttpStatusCode.OK, UnovaJson);
        var provider = CreateProvider(handler);

        // Act
        var entries = await provider.GetEntriesAsync(RegionalPokedex.UpdatedUnova, TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal([new RegionalPokedexEntry(0, 494), new RegionalPokedexEntry(1, 495)], entries);
        Assert.Equal("https://pokeapi.co/api/v2/pokedex/updated-unova/", Assert.Single(handler.RequestedUris).ToString());
    }

    /// <summary>Verifies that a downloaded Pokédex is cached on disk and reused by a new provider without a request.</summary>
    [Fact]
    public async Task Reuses_disk_cache_without_downloading_again()
    {
        // Arrange
        var firstHandler = new StubHandler(HttpStatusCode.OK, UnovaJson);
        await CreateProvider(firstHandler).GetEntriesAsync(RegionalPokedex.UpdatedUnova, TestContext.Current.CancellationToken);
        var secondHandler = new StubHandler(HttpStatusCode.InternalServerError, string.Empty);

        // Act
        var entries = await CreateProvider(secondHandler).GetEntriesAsync(RegionalPokedex.UpdatedUnova, TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(2, entries.Count);
        Assert.Empty(secondHandler.RequestedUris);
    }

    /// <summary>Verifies that repeated requests in one session are served from memory.</summary>
    [Fact]
    public async Task Serves_repeated_requests_from_memory()
    {
        // Arrange
        var handler = new StubHandler(HttpStatusCode.OK, UnovaJson);
        var provider = CreateProvider(handler);
        await provider.GetEntriesAsync(RegionalPokedex.UpdatedUnova, TestContext.Current.CancellationToken);
        Directory.Delete(cacheDirectory, recursive: true);

        // Act
        var entries = await provider.GetEntriesAsync(RegionalPokedex.UpdatedUnova, TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(2, entries.Count);
        Assert.Single(handler.RequestedUris);
    }

    /// <summary>Verifies that a corrupt cache file is replaced by a fresh download.</summary>
    [Fact]
    public async Task Downloads_again_when_cache_file_is_corrupt()
    {
        // Arrange
        Directory.CreateDirectory(cacheDirectory);
        await File.WriteAllTextAsync(
            Path.Combine(cacheDirectory, "pokedex-updated-unova.json"),
            "{ not json",
            TestContext.Current.CancellationToken);
        var handler = new StubHandler(HttpStatusCode.OK, UnovaJson);

        // Act
        var entries = await CreateProvider(handler).GetEntriesAsync(RegionalPokedex.UpdatedUnova, TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(2, entries.Count);
        Assert.Single(handler.RequestedUris);
    }

    /// <summary>Verifies that an HTTP failure is reported as unavailable numbering and isn't cached.</summary>
    [Fact]
    public async Task Reports_http_failure_as_unavailable()
    {
        // Arrange
        var handler = new StubHandler(HttpStatusCode.ServiceUnavailable, string.Empty);
        var provider = CreateProvider(handler);

        // Act
        var exception = await Record.ExceptionAsync(() =>
            provider.GetEntriesAsync(RegionalPokedex.Hoenn, TestContext.Current.CancellationToken).AsTask());

        // Assert
        Assert.IsType<RegionalPokedexUnavailableException>(exception);
        Assert.False(Directory.Exists(cacheDirectory) && Directory.EnumerateFiles(cacheDirectory).Any());
    }

    /// <summary>Verifies that invalid responses are rejected.</summary>
    [Theory]
    [InlineData("{ not json")]
    [InlineData("""{ "pokemon_entries": [] }""")]
    [InlineData("""{ "results": [] }""")]
    [InlineData("""{ "pokemon_entries": [ { "entry_number": 1 } ] }""")]
    [InlineData("""{ "pokemon_entries": [ { "entry_number": -1, "pokemon_species": { "url": "https://pokeapi.co/api/v2/pokemon-species/1/" } } ] }""")]
    [InlineData("""{ "pokemon_entries": [ { "entry_number": 1, "pokemon_species": { "url": "https://pokeapi.co/api/v2/pokemon-species/bulbasaur/" } } ] }""")]
    [InlineData("""{ "pokemon_entries": [ { "entry_number": 1, "pokemon_species": { "url": "https://pokeapi.co/api/v2/pokemon-species/1/" } }, { "entry_number": 1, "pokemon_species": { "url": "https://pokeapi.co/api/v2/pokemon-species/2/" } } ] }""")]
    [InlineData("""{ "pokemon_entries": [ { "entry_number": 1, "pokemon_species": { "url": "https://pokeapi.co/api/v2/pokemon-species/1/" } }, { "entry_number": 2, "pokemon_species": { "url": "https://pokeapi.co/api/v2/pokemon-species/1/" } } ] }""")]
    public void Rejects_invalid_response(string json)
    {
        // Arrange
        var parse = () => PokeApiRegionalPokedexProvider.Parse(json);

        // Act
        var exception = Record.Exception(parse);

        // Assert
        Assert.IsType<RegionalPokedexUnavailableException>(exception);
    }

    /// <summary>Verifies that every regional Pokédex has a PokéAPI resource name.</summary>
    [Fact]
    public void Every_regional_pokedex_has_a_resource_name()
    {
        // Arrange
        var pokedexes = Enum.GetValues<RegionalPokedex>();

        // Act
        var slugs = pokedexes.Select(PokeApiRegionalPokedexProvider.GetSlug).ToArray();

        // Assert
        Assert.Equal(
            [
                "kanto", "original-johto", "hoenn", "original-sinnoh", "extended-sinnoh", "updated-johto", "original-unova", "updated-unova",
                "kalos-central", "kalos-coastal", "kalos-mountain", "updated-hoenn", "original-alola", "original-melemele",
                "original-akala", "original-ulaula", "original-poni", "updated-alola", "updated-melemele", "updated-akala",
                "updated-ulaula", "updated-poni"
            ],
            slugs);
    }

    private PokeApiRegionalPokedexProvider CreateProvider(StubHandler handler) =>
        new(new HttpClient(handler), cacheDirectory);

    private sealed class StubHandler(HttpStatusCode statusCode, string body) : HttpMessageHandler
    {
        public List<Uri> RequestedUris { get; } = [];

        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken)
        {
            RequestedUris.Add(request.RequestUri!);
            return Task.FromResult(new HttpResponseMessage(statusCode)
            {
                Content = new StringContent(body, Encoding.UTF8, "application/json")
            });
        }
    }
}
