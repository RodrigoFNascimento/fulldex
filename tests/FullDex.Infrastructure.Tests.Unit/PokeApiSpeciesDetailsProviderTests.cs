using FullDex.Application;
using Xunit;

namespace FullDex.Infrastructure.Tests.Unit;

/// <summary>
/// Verifies parsing and cleaning of PokéAPI Pokédex entries.
/// </summary>
public sealed class PokeApiSpeciesDetailsProviderTests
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

    /// <summary>
    /// Verifies that invalid Pokémon responses are rejected.
    /// </summary>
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

    /// <summary>
    /// Verifies that soft hyphens at line breaks join words and other breaks become spaces.
    /// </summary>
    [Fact]
    public void Description_with_line_breaks_is_joined_into_one_line()
    {
        // Arrange
        const string text = "It runs\nsilently in the\fnight. It is fero­\ncious.";

        // Act
        var cleaned = PokeApiSpeciesDetailsProvider.CleanDescription(text);

        // Assert
        Assert.Equal("It runs silently in the night. It is ferocious.", cleaned);
    }
}
