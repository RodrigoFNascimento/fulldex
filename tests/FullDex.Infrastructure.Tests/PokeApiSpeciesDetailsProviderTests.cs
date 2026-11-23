using System.Net;
using System.Text;
using FullDex.Application;
using FullDex.Domain;
using Xunit;

namespace FullDex.Infrastructure.Tests;

/// <summary>
/// Verifies retrieval, selection, and caching of PokéAPI species Pokédex entries.
/// </summary>
public sealed class PokeApiSpeciesDetailsProviderTests : IDisposable
{
    private const string SpeciesJson = """
        {
          "id": 35,
          "name": "clefairy",
          "genera": [
            { "genus": "Fairy Pokémon", "language": { "name": "en" } },
            { "genus": "Pokémon Hada", "language": { "name": "es" } }
          ],
          "flavor_text_entries": [
            { "flavor_text": "Ruby text.", "language": { "name": "en" }, "version": { "name": "ruby" } },
            { "flavor_text": "Its magical and\fcute appeal\nhas many admirers.", "language": { "name": "en" }, "version": { "name": "black-2" } },
            { "flavor_text": "Texto de Negro 2.", "language": { "name": "es" }, "version": { "name": "black-2" } },
            { "flavor_text": "Latest text.", "language": { "name": "en" }, "version": { "name": "sword" } }
          ],
          "color": { "name": "pink" }
        }
        """;

    private const string PokemonJson = """
        {
          "id": 35,
          "height": 6,
          "weight": 75,
          "types": [ { "slot": 1, "type": { "name": "fairy" } } ],
          "past_types": [
            { "generation": { "name": "generation-v" }, "types": [ { "slot": 1, "type": { "name": "normal" } } ] }
          ],
          "moves": [ { "move": { "name": "pound" } } ]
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

    /// <summary>Verifies that the entry uses the game's description, the game generation's types, and metric units.</summary>
    [Fact]
    public async Task Returns_the_entry_the_game_shows()
    {
        // Arrange
        var handler = new StubHandler();
        var provider = CreateProvider(handler);

        // Act
        var details = await provider.GetDetailsAsync(35, GameFamily.Black2White2, "en", null, TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal("Fairy Pokémon", details.Category);
        Assert.Equal([PokemonType.Normal], details.Types);
        Assert.Equal(0.6m, details.HeightMeters);
        Assert.Equal(7.5m, details.WeightKilograms);
        Assert.Equal("Its magical and cute appeal has many admirers.", details.Description);
        Assert.Equal(
            ["https://pokeapi.co/api/v2/pokemon-species/35/", "https://pokeapi.co/api/v2/pokemon/35/"],
            handler.RequestedUris.Select(uri => uri.ToString()));
    }

    /// <summary>Verifies that the preferred language is used when it has text.</summary>
    [Fact]
    public async Task Uses_the_preferred_language()
    {
        // Arrange
        var provider = CreateProvider(new StubHandler());

        // Act
        var details = await provider.GetDetailsAsync(35, GameFamily.Black2White2, "es", null, TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal("Pokémon Hada", details.Category);
        Assert.Equal("Texto de Negro 2.", details.Description);
    }

    /// <summary>Verifies that a regional form reads that form's Pokémon resource and caches it apart from the regular form.</summary>
    [Fact]
    public async Task Regional_form_reads_its_own_pokemon_resource()
    {
        // Arrange
        var handler = new StubHandler();
        var provider = CreateProvider(handler);

        // Act
        await provider.GetDetailsAsync(35, GameFamily.SunMoon, "en", RegionalForm.Alolan, TestContext.Current.CancellationToken);

        // Assert
        Assert.Contains(handler.RequestedUris, uri => uri.AbsolutePath.EndsWith("/pokemon/clefairy-alola/", StringComparison.Ordinal));
        Assert.True(File.Exists(Path.Combine(cacheDirectory, "species-35-alola.json")));
        Assert.False(File.Exists(Path.Combine(cacheDirectory, "species-35.json")));
    }

    /// <summary>Verifies that English is used when the preferred language has no text.</summary>
    [Fact]
    public async Task Falls_back_to_english()
    {
        // Arrange
        var provider = CreateProvider(new StubHandler());

        // Act
        var details = await provider.GetDetailsAsync(35, GameFamily.RubySapphireEmerald, "fr", null, TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal("Fairy Pokémon", details.Category);
        Assert.Equal("Ruby text.", details.Description);
    }

    /// <summary>Verifies that the latest types and description are used when the game is unknown.</summary>
    [Fact]
    public async Task Uses_latest_data_when_game_is_unknown()
    {
        // Arrange
        var provider = CreateProvider(new StubHandler());

        // Act
        var details = await provider.GetDetailsAsync(35, game: null, "en", null, TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal([PokemonType.Fairy], details.Types);
        Assert.Equal("Latest text.", details.Description);
    }

    /// <summary>Verifies that a game without a description for the species has no description.</summary>
    [Fact]
    public async Task Has_no_description_when_the_game_has_none()
    {
        // Arrange
        var provider = CreateProvider(new StubHandler());

        // Act
        var details = await provider.GetDetailsAsync(35, GameFamily.FireRedLeafGreen, "en", null, TestContext.Current.CancellationToken);

        // Assert
        Assert.Null(details.Description);
    }

    /// <summary>Verifies that a downloaded entry is cached on disk, trimmed, and reused by a new provider without a request.</summary>
    [Fact]
    public async Task Reuses_trimmed_disk_cache_without_downloading_again()
    {
        // Arrange
        await CreateProvider(new StubHandler()).GetDetailsAsync(35, GameFamily.Black2White2, "en", null, TestContext.Current.CancellationToken);
        var secondHandler = new StubHandler(HttpStatusCode.InternalServerError);

        // Act
        var details = await CreateProvider(secondHandler).GetDetailsAsync(35, GameFamily.Black2White2, "en", null, TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal("Fairy Pokémon", details.Category);
        Assert.Empty(secondHandler.RequestedUris);
        var cached = await File.ReadAllTextAsync(Path.Combine(cacheDirectory, "species-35.json"), TestContext.Current.CancellationToken);
        Assert.DoesNotContain("moves", cached, StringComparison.Ordinal);
        Assert.DoesNotContain("color", cached, StringComparison.Ordinal);
    }

    /// <summary>Verifies that an HTTP failure is reported as an unavailable entry and isn't cached.</summary>
    [Fact]
    public async Task Reports_http_failure_as_unavailable()
    {
        // Arrange
        var provider = CreateProvider(new StubHandler(HttpStatusCode.ServiceUnavailable));

        // Act
        var exception = await Record.ExceptionAsync(() =>
            provider.GetDetailsAsync(35, GameFamily.Black2White2, "en", null, TestContext.Current.CancellationToken).AsTask());

        // Assert
        Assert.IsType<SpeciesDetailsUnavailableException>(exception);
        Assert.False(Directory.Exists(cacheDirectory) && Directory.EnumerateFiles(cacheDirectory).Any());
    }

    /// <summary>Verifies that invalid Pokémon responses are rejected.</summary>
    [Theory]
    [InlineData("{ not json")]
    [InlineData("""{ "height": 6, "weight": 75 }""")]
    [InlineData("""{ "height": 0, "weight": 75, "types": [ { "slot": 1, "type": { "name": "fairy" } } ] }""")]
    [InlineData("""{ "height": 6, "weight": 75, "types": [] }""")]
    [InlineData("""{ "height": 6, "weight": 75, "types": [ { "slot": 1, "type": { "name": "shadow" } } ] }""")]
    [InlineData("""{ "height": 6, "weight": 75, "types": [ { "slot": 1, "type": { "name": "fairy" } } ], "past_types": [ { "generation": { "name": "gen-5" }, "types": [ { "slot": 1, "type": { "name": "normal" } } ] } ] }""")]
    public void Rejects_invalid_response(string pokemonJson)
    {
        // Arrange
        var parse = () => PokeApiSpeciesDetailsProvider.Parse(PokeApiSpeciesDetailsProvider.Combine(SpeciesJson, pokemonJson));

        // Act
        var exception = Record.Exception(parse);

        // Assert
        Assert.IsType<SpeciesDetailsUnavailableException>(exception);
    }

    /// <summary>Verifies that soft hyphens at line breaks join words and other breaks become spaces.</summary>
    [Fact]
    public void Joins_description_lines()
    {
        // Arrange
        const string text = "It runs\nsilently in the\fnight. It is fero­\ncious.";

        // Act
        var cleaned = PokeApiSpeciesDetailsProvider.CleanDescription(text);

        // Assert
        Assert.Equal("It runs silently in the night. It is ferocious.", cleaned);
    }

    /// <summary>Verifies that every game family selects at least one game version and a supported generation.</summary>
    [Fact]
    public void Every_game_family_has_versions_and_a_generation()
    {
        // Arrange
        var families = Enum.GetValues<GameFamily>();

        // Act
        var versions = families.Select(PokeApiSpeciesDetailsProvider.GetVersions).ToArray();
        var generations = families.Select(PokeApiSpeciesDetailsProvider.GetGeneration).ToArray();

        // Assert
        Assert.All(versions, Assert.NotEmpty);
        Assert.All(generations, generation => Assert.InRange(generation, 3, 7));
    }

    private PokeApiSpeciesDetailsProvider CreateProvider(StubHandler handler) =>
        new(new HttpClient(handler), cacheDirectory);

    private sealed class StubHandler(HttpStatusCode statusCode = HttpStatusCode.OK) : HttpMessageHandler
    {
        public List<Uri> RequestedUris { get; } = [];

        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken)
        {
            RequestedUris.Add(request.RequestUri!);
            var body = request.RequestUri!.AbsolutePath.Contains("pokemon-species", StringComparison.Ordinal)
                ? SpeciesJson
                : PokemonJson;
            return Task.FromResult(new HttpResponseMessage(statusCode)
            {
                Content = new StringContent(statusCode == HttpStatusCode.OK ? body : string.Empty, Encoding.UTF8, "application/json")
            });
        }
    }
}
