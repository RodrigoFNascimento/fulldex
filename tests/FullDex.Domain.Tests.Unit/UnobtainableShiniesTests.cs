using Xunit;

namespace FullDex.Domain.Tests.Unit;

/// <summary>
/// Tests the species that were never available as shiny Pokémon.
/// </summary>
public sealed class UnobtainableShiniesTests
{
    /// <summary>
    /// Verifies that a species is listed only in the generations that never gave a shiny one.
    /// </summary>
    [Theory]
    [InlineData(251, 2, false)]
    [InlineData(251, 3, true)]
    [InlineData(251, 7, false)]
    [InlineData(493, 5, true)]
    [InlineData(493, 6, false)]
    [InlineData(494, 6, true)]
    [InlineData(718, 6, true)]
    [InlineData(718, 7, false)]
    [InlineData(807, 7, true)]
    [InlineData(150, 6, false)]
    public void Species_are_listed_only_in_the_generations_without_a_shiny_one(int speciesId, int generation, bool expected)
    {
        // Arrange
        var species = speciesId;

        // Act
        var isListed = UnobtainableShinies.Contains(species, generation);

        // Assert
        Assert.Equal(expected, isListed);
    }
}
