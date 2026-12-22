using FullDex.Application;
using Xunit;

namespace FullDex.Infrastructure.Tests.Unit;

/// <summary>
/// Tests the external reference-data mapping boundary.
/// </summary>
public sealed class ExternalReferenceDataMapperTests
{
    /// <summary>Verifies that external entries map to application entries.</summary>
    [Fact]
    public void Maps_external_entries_to_application_entries()
    {
        // Arrange
        var mapper = new ExternalReferenceDataMapper();
        var entries = new[]
        {
            new ExternalReferenceDataEntry("wiki:one", 1, "Example One"),
            new ExternalReferenceDataEntry("wiki:two", 2, "Example Two")
        };

        // Act
        var result = mapper.Map(entries);

        // Assert
        Assert.Equal(
            [new ReferenceDataEntry(1, "Example One"), new ReferenceDataEntry(2, "Example Two")],
            result);
    }

    /// <summary>Verifies that duplicate source keys are rejected.</summary>
    [Fact]
    public void Rejects_duplicate_source_keys()
    {
        // Arrange
        var mapper = new ExternalReferenceDataMapper();
        var entries = new[]
        {
            new ExternalReferenceDataEntry("wiki:duplicate", 1, "Example One"),
            new ExternalReferenceDataEntry("wiki:duplicate", 2, "Example Two")
        };

        // Act
        var exception = Assert.Throws<ReferenceDataValidationException>(() => mapper.Map(entries));

        // Assert
        Assert.Contains("source key must be unique", exception.Message);
    }

    /// <summary>Verifies that duplicate species identifiers are rejected.</summary>
    [Fact]
    public void Rejects_duplicate_species_identifiers()
    {
        // Arrange
        var mapper = new ExternalReferenceDataMapper();
        var entries = new[]
        {
            new ExternalReferenceDataEntry("wiki:one", 1, "Example One"),
            new ExternalReferenceDataEntry("wiki:two", 1, "Duplicate")
        };

        // Act
        var exception = Assert.Throws<ReferenceDataValidationException>(() => mapper.Map(entries));

        // Assert
        Assert.Contains("speciesId must be positive and unique", exception.Message);
    }

    /// <summary>Verifies that empty external collections are rejected.</summary>
    [Fact]
    public void Rejects_empty_external_collections()
    {
        // Arrange
        var mapper = new ExternalReferenceDataMapper();

        // Act
        var exception = Assert.Throws<ReferenceDataValidationException>(() => mapper.Map([]));

        // Assert
        Assert.Contains("cannot be empty", exception.Message);
    }
}
