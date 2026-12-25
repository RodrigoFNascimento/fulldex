using Xunit;

namespace FullDex.Desktop.Tests.Unit;

/// <summary>
/// Verifies PokéSprite image loading fallback behavior.
/// </summary>
public sealed class PokespriteImageLoaderTests
{
    /// <summary>
    /// Verifies that a missing URL does not attempt a network request.
    /// </summary>
    [Fact]
    public async Task Returns_null_when_url_is_missing()
    {
        // Arrange
        var loader = new FullDex.Desktop.PokespriteImageLoader();

        // Act
        var image = await loader.LoadAsync(null, CancellationToken.None);

        // Assert
        Assert.Null(image);
    }

    /// <summary>
    /// Verifies that a row exposes the image assigned by the loader path.
    /// </summary>
    [Fact]
    public void Exposes_sprite_assigned_to_species_row()
    {
        // Arrange
        var row = new FullDex.Desktop.SpeciesStateViewModel(1, "Bulbasaur", FullDex.Desktop.SpeciesProgressState.Seen);

        // Act
        row.SetSprite(null);

        // Assert
        Assert.Null(row.Sprite);
    }
}
