using Xunit;

namespace FullDex.Infrastructure.Tests.Unit;

/// <summary>
/// Tests mapping Pokédex flags to domain progress.
/// </summary>
public sealed class PokedexProgressMapperTests
{
    /// <summary>
    /// Verifies that flag positions become one-based species identifiers.
    /// </summary>
    [Fact]
    public void Maps_seen_and_caught_flags_to_species_identifiers()
    {
        // Arrange
        var seenFlags = new[] { false, true, false, true };
        var caughtFlags = new[] { false, false, false, true };

        // Act
        var progress = PokedexProgressMapper.Map(seenFlags, caughtFlags);

        // Assert
        Assert.Equal(2, progress.SeenCount);
        Assert.Equal(1, progress.CaughtCount);
        Assert.Equal(4, progress.TotalSpecies);
        Assert.Equal([2, 4], progress.SeenSpecies.OrderBy(species => species));
        Assert.Equal([4], progress.CaughtSpecies.OrderBy(species => species));
    }

    /// <summary>
    /// Verifies that invalid flag shapes are rejected.
    /// </summary>
    [Fact]
    public void Rejects_invalid_flag_sequences()
    {
        // Arrange
        var seenFlags = new[] { true, false };
        var caughtFlags = new[] { false };

        // Act
        var mismatched = Record.Exception(() => PokedexProgressMapper.Map(seenFlags, caughtFlags));
        var empty = Record.Exception(() => PokedexProgressMapper.Map([], []));

        // Assert
        Assert.IsType<ArgumentException>(mismatched);
        Assert.IsType<ArgumentException>(empty);
    }
}
