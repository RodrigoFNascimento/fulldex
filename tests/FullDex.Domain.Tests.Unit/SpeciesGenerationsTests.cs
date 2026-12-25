using Xunit;

namespace FullDex.Domain.Tests.Unit;

/// <summary>
/// Tests the generation that introduced each species.
/// </summary>
public sealed class SpeciesGenerationsTests
{
    /// <summary>
    /// Verifies the first and last species of each generation.
    /// </summary>
    [Theory]
    [InlineData(1, 1)]
    [InlineData(151, 1)]
    [InlineData(152, 2)]
    [InlineData(252, 3)]
    [InlineData(386, 3)]
    [InlineData(387, 4)]
    [InlineData(494, 5)]
    [InlineData(650, 6)]
    [InlineData(722, 7)]
    [InlineData(809, 7)]
    public void Species_belong_to_the_generation_that_introduced_them(int speciesId, int expected)
    {
        // Arrange
        var species = speciesId;

        // Act
        var generation = SpeciesGenerations.GetGeneration(species);

        // Assert
        Assert.Equal(expected, generation);
    }

    /// <summary>
    /// Verifies that a species outside Generations I to VII is rejected.
    /// </summary>
    [Theory]
    [InlineData(0)]
    [InlineData(810)]
    public void Unknown_species_are_rejected(int speciesId)
    {
        // Arrange
        var species = speciesId;

        // Act
        var exception = Record.Exception(() => SpeciesGenerations.GetGeneration(species));

        // Assert
        Assert.IsType<ArgumentOutOfRangeException>(exception);
    }
}
