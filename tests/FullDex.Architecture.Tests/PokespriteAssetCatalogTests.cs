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
