using FullDex.Infrastructure.Tests.Integration.Fixtures;
using Xunit;

namespace FullDex.Infrastructure.Tests.Integration;

/// <summary>
/// Verifies the synthetic save fixture catalog.
/// </summary>
public sealed class SyntheticSaveFixturesTests
{
    /// <summary>
    /// Verifies that every documented family has a correctly sized synthetic container.
    /// </summary>
    [Fact]
    public void Supported_families_have_documented_container_sizes()
    {
        // Arrange
        var fixtures = SyntheticSaveFixtures.SupportedFamilies;

        // Act
        var actualLengths = fixtures.Select(fixture => fixture.Bytes.Length).ToArray();

        // Assert
        Assert.Equal(fixtures.Select(fixture => fixture.ExpectedLength), actualLengths);
        Assert.Equal(12, fixtures.Count);
        Assert.Equal(12, fixtures.Select(fixture => fixture.Name).Distinct().Count());
    }

    /// <summary>
    /// Verifies that all supported Generation IV families have Nintendo DS-shaped fixtures.
    /// </summary>
    [Fact]
    public void Generation_four_families_have_nintendo_ds_container_shapes()
    {
        // Arrange
        var fixtures = SyntheticSaveFixtures.SupportedFamilies
            .Where(fixture => fixture.Name.StartsWith("nds-", StringComparison.Ordinal))
            .Where(fixture => fixture.Name.Contains("diamond-pearl", StringComparison.Ordinal)
                || fixture.Name.Contains("platinum", StringComparison.Ordinal)
                || fixture.Name.Contains("heart-gold-soul-silver", StringComparison.Ordinal))
            .ToArray();

        // Act
        var lengths = fixtures.Select(fixture => fixture.Bytes.Length).ToArray();

        // Assert
        Assert.Equal(3, fixtures.Length);
        Assert.All(lengths, length => Assert.Equal(SyntheticSaveFixtures.NintendoDsContainerLength, length));
    }

    /// <summary>
    /// Verifies that size-invalid inputs differ from their required container lengths.
    /// </summary>
    [Fact]
    public void Invalid_container_sizes_are_outside_their_contract()
    {
        // Arrange
        var fixtures = SyntheticSaveFixtures.InvalidContainerSizes;

        // Act
        var invalidFixtures = fixtures
            .Where(fixture => fixture.Bytes.Length != fixture.ExpectedLength)
            .ToArray();

        // Assert
        Assert.Equal(fixtures.Count, invalidFixtures.Length);
        Assert.Contains(invalidFixtures, fixture => fixture.Name == "gba-truncated");
        Assert.Contains(invalidFixtures, fixture => fixture.Name == "gba-oversized");
        Assert.Contains(invalidFixtures, fixture => fixture.Name == "nds-truncated");
        Assert.Contains(invalidFixtures, fixture => fixture.Name == "nds-oversized");
    }

    /// <summary>
    /// Verifies that family markers make each generated fixture deterministic and distinguishable.
    /// </summary>
    [Fact]
    public void Supported_family_shapes_have_distinct_markers()
    {
        // Arrange
        var fixtures = SyntheticSaveFixtures.SupportedFamilies;

        // Act
        var markers = fixtures.Select(fixture => fixture.Bytes[0]).ToArray();

        // Assert
        Assert.Equal(markers.Length, markers.Distinct().Count());
        Assert.DoesNotContain((byte)0, markers);
    }
}
