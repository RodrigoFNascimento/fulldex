using FullDex.Application;
using Xunit;

namespace FullDex.Infrastructure.Tests.Unit;

/// <summary>
/// Verifies parsing of PokéAPI regional Pokédexes.
/// </summary>
public sealed class PokeApiRegionalPokedexProviderTests
{
    /// <summary>
    /// Verifies that invalid responses are rejected.
    /// </summary>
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
}
