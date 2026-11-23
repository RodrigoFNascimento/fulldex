using System.Net;
using System.Text;
using FullDex.Application;
using FullDex.Domain;
using Xunit;

namespace FullDex.Infrastructure.Tests;

/// <summary>
/// Verifies retrieval, power selection, and caching of PokéAPI move data.
/// </summary>
public sealed class PokeApiMoveDataProviderTests : IDisposable
{
    private const string TackleJson = """
        {
          "id": 33,
          "name": "tackle",
          "power": 40,
          "damage_class": { "name": "physical" },
          "past_values": [
            { "power": 35, "accuracy": 95, "version_group": { "name": "black-white", "url": "https://pokeapi.co/api/v2/version-group/11/" } },
            { "power": 50, "accuracy": null, "version_group": { "name": "sun-moon", "url": "https://pokeapi.co/api/v2/version-group/17/" } }
          ],
          "learned_by_pokemon": [ { "name": "bulbasaur" } ]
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

    /// <summary>Verifies that each game gets the power it used, from the first change after its version group.</summary>
    [Theory]
    [InlineData(GameFamily.FireRedLeafGreen, 35)]
    [InlineData(GameFamily.HeartGoldSoulSilver, 35)]
    [InlineData(GameFamily.BlackWhite, 50)]
    [InlineData(GameFamily.Black2White2, 50)]
    [InlineData(GameFamily.XY, 50)]
    [InlineData(GameFamily.OmegaRubyAlphaSapphire, 50)]
    [InlineData(GameFamily.SunMoon, 40)]
    [InlineData(GameFamily.UltraSunUltraMoon, 40)]
    public async Task Returns_the_power_of_the_game(GameFamily game, int expectedPower)
    {
        // Arrange
        var handler = new StubHandler(TackleJson);
        var provider = new PokeApiMoveDataProvider(new HttpClient(handler), cacheDirectory);

        // Act
        var data = await provider.GetMoveAsync(33, game, TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(new MoveBattleData(expectedPower, MoveCategory.Physical), data);
        Assert.Equal(["https://pokeapi.co/api/v2/move/33/"], handler.RequestedUris.Select(uri => uri.ToString()));
    }

    /// <summary>Verifies that a status move has no power.</summary>
    [Fact]
    public void Status_move_has_no_power()
    {
        // Arrange
        var json = PokeApiMoveDataProvider.Reduce("""{ "id": 45, "power": null, "damage_class": { "name": "status" }, "past_values": [] }""");

        // Act
        var data = PokeApiMoveDataProvider.Select(PokeApiMoveDataProvider.Parse(json, 45), GameFamily.RubySapphireEmerald);

        // Assert
        Assert.Equal(new MoveBattleData(null, MoveCategory.Status), data);
    }

    /// <summary>Verifies that a cached move is reused by a new provider without a request, keeping only the fields FullDex uses.</summary>
    [Fact]
    public async Task Reuses_disk_cache_without_request()
    {
        // Arrange
        var first = new PokeApiMoveDataProvider(new HttpClient(new StubHandler(TackleJson)), cacheDirectory);
        await first.GetMoveAsync(33, GameFamily.FireRedLeafGreen, TestContext.Current.CancellationToken);
        var handler = new StubHandler(TackleJson);
        var second = new PokeApiMoveDataProvider(new HttpClient(handler), cacheDirectory);

        // Act
        var data = await second.GetMoveAsync(33, GameFamily.Black2White2, TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(50, data.Power);
        Assert.Empty(handler.RequestedUris);
        Assert.DoesNotContain(
            "bulbasaur",
            await File.ReadAllTextAsync(Path.Combine(cacheDirectory, "move-33.json"), TestContext.Current.CancellationToken),
            StringComparison.Ordinal);
    }

    /// <summary>Verifies that a failed request is reported as unavailable move data.</summary>
    [Fact]
    public async Task Failed_request_throws_unavailable()
    {
        // Arrange
        var provider = new PokeApiMoveDataProvider(new HttpClient(new StubHandler(TackleJson, HttpStatusCode.ServiceUnavailable)), cacheDirectory);

        // Act
        var exception = await Record.ExceptionAsync(() => provider.GetMoveAsync(33, GameFamily.FireRedLeafGreen, TestContext.Current.CancellationToken).AsTask());

        // Assert
        Assert.IsType<MoveDataUnavailableException>(exception);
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
