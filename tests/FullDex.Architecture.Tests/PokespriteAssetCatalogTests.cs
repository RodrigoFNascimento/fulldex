using Xunit;

namespace FullDex.Architecture.Tests;

/// <summary>
/// Verifies PokéSprite asset URL mapping.
/// </summary>
public sealed class PokespriteAssetCatalogTests
{
    /// <summary>Verifies canonical species names map to the regular PokéSprite path.</summary>
    [Fact]
    public void Maps_canonical_species_name_to_sprite_url()
    {
        // Arrange
        const string name = "Bulbasaur";

        // Act
        var url = FullDex.Desktop.PokespriteAssetCatalog.GetRegularSpriteUrl(name);

        // Assert
        Assert.Equal(
            "https://raw.githubusercontent.com/msikma/pokesprite/master/pokemon-gen8/regular/bulbasaur.png",
            url);
    }

    /// <summary>Verifies an Alolan form maps to its PokéSprite sprite.</summary>
    [Fact]
    public void Maps_alolan_form_to_its_sprite_url()
    {
        // Arrange
        const string name = "Vulpix";

        // Act
        var url = FullDex.Desktop.PokespriteAssetCatalog.GetRegularSpriteUrl(name, FullDex.Domain.RegionalForm.Alolan);

        // Assert
        Assert.Equal(
            "https://raw.githubusercontent.com/msikma/pokesprite/master/pokemon-gen8/regular/vulpix-alola.png",
            url);
    }

    /// <summary>Verifies punctuation and gender markers map to PokéSprite slugs.</summary>
    [Fact]
    public void Maps_punctuation_and_gender_markers_to_sprite_slug()
    {
        // Arrange
        const string name = "Nidoran♀";

        // Act
        var url = FullDex.Desktop.PokespriteAssetCatalog.GetRegularSpriteUrl(name);

        // Assert
        Assert.EndsWith("/nidoran-f.png", url, StringComparison.Ordinal);
    }

    /// <summary>Verifies that accented letters lose their accents, as PokéSprite names its files.</summary>
    [Theory]
    [InlineData("Flabébé", "/flabebe.png")]
    [InlineData("Flabébé", "/flabebe.png")]
    [InlineData("Type: Null", "/type-null.png")]
    public void Strips_accents_from_sprite_slug(string name, string expectedEnding)
    {
        // Arrange
        var displayName = name;

        // Act
        var url = FullDex.Desktop.PokespriteAssetCatalog.GetRegularSpriteUrl(displayName);

        // Assert
        Assert.EndsWith(expectedEnding, url, StringComparison.Ordinal);
    }

    /// <summary>Verifies that an empty display name does not produce a broken URL.</summary>
    [Fact]
    public void Returns_null_for_empty_display_name()
    {
        // Arrange
        const string name = " ";

        // Act
        var url = FullDex.Desktop.PokespriteAssetCatalog.GetRegularSpriteUrl(name);

        // Assert
        Assert.Null(url);
    }
}
