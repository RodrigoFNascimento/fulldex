using Xunit;

namespace FullDex.Infrastructure.Tests.Integration;

/// <summary>
/// Tests the PKHeX-backed species name provider.
/// </summary>
public sealed class PkhexSpeciesNameProviderTests
{
    /// <summary>
    /// Verifies that the first species resolves to its canonical name.
    /// </summary>
    [Fact]
    public void Resolves_bulbasaur_name()
    {
        // Arrange
        var provider = new PkhexSpeciesNameProvider();

        // Act
        var name = provider.GetName(1);

        // Assert
        Assert.Equal("Bulbasaur", name);
    }

    /// <summary>
    /// Verifies that an invalid species identifier has no name.
    /// </summary>
    [Fact]
    public void Returns_null_for_invalid_species_identifier()
    {
        // Arrange
        var provider = new PkhexSpeciesNameProvider();

        // Act
        var name = provider.GetName(0);

        // Assert
        Assert.Null(name);
    }
}
