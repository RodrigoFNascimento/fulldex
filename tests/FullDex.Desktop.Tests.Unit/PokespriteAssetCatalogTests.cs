using Xunit;

namespace FullDex.Desktop.Tests.Unit;

/// <summary>
/// Verifies PokéSprite asset URL mapping.
/// </summary>
public sealed class PokespriteAssetCatalogTests
{
    /// <summary>
    /// Verifies canonical species names map to the regular PokéSprite path.
    /// </summary>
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

    /// <summary>
    /// Verifies an Alolan form maps to its PokéSprite sprite.
    /// </summary>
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

    /// <summary>
    /// Verifies punctuation and gender markers map to PokéSprite slugs.
    /// </summary>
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

    /// <summary>
    /// Verifies that accented letters lose their accents, as PokéSprite names its files.
    /// </summary>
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

    /// <summary>
    /// Verifies that an empty display name does not produce a broken URL.
    /// </summary>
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

    /// <summary>
    /// Verifies that a form maps to its PokéSprite sprite, including the forms whose sprite names differ from the
    /// games' form names.
    /// </summary>
    /// <param name="name">The species name.</param>
    /// <param name="form">The form number.</param>
    /// <param name="formName">The form's English name.</param>
    /// <param name="expectedFile">The expected sprite file.</param>
    [Theory]
    [InlineData("Burmy", 0, "Plant", "burmy.png")]
    [InlineData("Burmy", 1, "Sandy", "burmy-sandy.png")]
    [InlineData("Unown", 26, "!", "unown-exclamation.png")]
    [InlineData("Unown", 27, "?", "unown-question.png")]
    [InlineData("Vivillon", 0, "Icy Snow", "vivillon-icy-snow.png")]
    [InlineData("Vivillon", 6, "Meadow", "vivillon.png")]
    [InlineData("Vivillon", 19, "Poké Ball", "vivillon-poke-ball.png")]
    [InlineData("Pikachu", 4, "Ph.D.", "pikachu-phd.png")]
    [InlineData("Pikachu", 1, "Original", "pikachu-original-cap.png")]
    [InlineData("Pichu", 1, "Spiky", "pichu-spiky-eared.png")]
    [InlineData("Basculin", 1, "Blue", "basculin-blue-striped.png")]
    [InlineData("Genesect", 1, "Water", "genesect-douse.png")]
    [InlineData("Minior", 7, "C-Red", "minior-red.png")]
    [InlineData("Oricorio", 2, "Pa’u", "oricorio-pau.png")]
    [InlineData("Zygarde", 1, "10%", "zygarde-10.png")]
    [InlineData("Rattata", 1, "Alola", "rattata-alola.png")]
    public void Maps_form_to_its_sprite_url(string name, int form, string formName, string expectedFile)
    {
        // Arrange
        const string baseUrl = "https://raw.githubusercontent.com/msikma/pokesprite/master/pokemon-gen8/regular/";

        // Act
        var url = FullDex.Desktop.PokespriteAssetCatalog.GetFormSpriteUrl(name, form, formName);

        // Assert
        Assert.Equal(baseUrl + expectedFile, url);
    }

    /// <summary>
    /// Verifies that a shiny sprite has the regular one's file name in the shiny folder.
    /// </summary>
    [Fact]
    public void Maps_a_regular_sprite_to_its_shiny_sprite()
    {
        // Arrange
        var regular = FullDex.Desktop.PokespriteAssetCatalog.GetFormSpriteUrl("Burmy", 1, "Sandy");

        // Act
        var shiny = FullDex.Desktop.PokespriteAssetCatalog.GetShinySpriteUrl(regular);
        var none = FullDex.Desktop.PokespriteAssetCatalog.GetShinySpriteUrl(null);

        // Assert
        Assert.Equal("https://raw.githubusercontent.com/msikma/pokesprite/master/pokemon-gen8/shiny/burmy-sandy.png", shiny);
        Assert.Null(none);
    }
}
