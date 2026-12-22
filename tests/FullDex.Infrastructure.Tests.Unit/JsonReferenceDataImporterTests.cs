using FullDex.Application;
using System.Text;
using Xunit;

namespace FullDex.Infrastructure.Tests.Unit;

/// <summary>
/// Tests provenance-aware JSON reference-data import and validation.
/// </summary>
public sealed class JsonReferenceDataImporterTests
{
    /// <summary>Verifies that a complete reference-data document is imported.</summary>
    [Fact]
    public async Task Imports_a_valid_reference_data_document()
    {
        // Arrange
        var importer = new JsonReferenceDataImporter();
        using var document = CreateStream("""
            {
              "schemaVersion": "1.0",
              "provenance": {
                "sourceUrl": "https://example.test/reference-data",
                "retrievedOn": "2026-01-15",
                "license": "CC BY 4.0",
                "transformation": "Normalized names and retained stable identifiers.",
                "requiredAtRuntime": true
              },
              "entries": [
                { "speciesId": 1, "name": "Example One" },
                { "speciesId": 2, "name": "Example Two" }
              ]
            }
            """);

        // Act
        var result = await importer.ImportAsync(document, TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal("1.0", result.SchemaVersion);
        Assert.Equal("https://example.test/reference-data", result.Provenance.SourceUrl);
        Assert.Equal(new DateOnly(2026, 1, 15), result.Provenance.RetrievedOn);
        Assert.True(result.Provenance.RequiredAtRuntime);
        Assert.Equal([1, 2], result.Entries.Select(entry => entry.SpeciesId));
    }

    /// <summary>Verifies that malformed JSON is rejected.</summary>
    [Fact]
    public async Task Rejects_malformed_json()
    {
        // Arrange
        var importer = new JsonReferenceDataImporter();
        using var document = CreateStream("{\"schemaVersion\":\"1.0\"");

        // Act
        var exception = await Assert.ThrowsAsync<ReferenceDataValidationException>(
            async () => await importer.ImportAsync(document, TestContext.Current.CancellationToken));

        // Assert
        Assert.Contains("valid JSON", exception.Message);
    }

    /// <summary>Verifies that unsupported schema versions are rejected.</summary>
    [Fact]
    public async Task Rejects_unsupported_schema_versions()
    {
        // Arrange
        var importer = new JsonReferenceDataImporter();
        using var document = CreateStream("""
            {
              "schemaVersion": "2.0",
              "provenance": {},
              "entries": []
            }
            """);

        // Act
        var exception = await Assert.ThrowsAsync<ReferenceDataValidationException>(
            async () => await importer.ImportAsync(document, TestContext.Current.CancellationToken));

        // Assert
        Assert.Contains("not supported", exception.Message);
    }

    /// <summary>Verifies that all required provenance fields are enforced.</summary>
    [Fact]
    public async Task Rejects_incomplete_provenance()
    {
        // Arrange
        var importer = new JsonReferenceDataImporter();
        using var document = CreateStream("""
            {
              "schemaVersion": "1.0",
              "provenance": {
                "sourceUrl": "https://example.test/reference-data",
                "retrievedOn": "2026-01-15",
                "license": "CC BY 4.0",
                "transformation": "No transformation."
              },
              "entries": [{ "speciesId": 1, "name": "Example One" }]
            }
            """);

        // Act
        var exception = await Assert.ThrowsAsync<ReferenceDataValidationException>(
            async () => await importer.ImportAsync(document, TestContext.Current.CancellationToken));

        // Assert
        Assert.Contains("requiredAtRuntime", exception.Message);
    }

    /// <summary>Verifies that invalid retrieval dates are rejected.</summary>
    [Fact]
    public async Task Rejects_invalid_retrieval_dates()
    {
        // Arrange
        var importer = new JsonReferenceDataImporter();
        using var document = CreateStream(CreateValidJson().Replace("2026-01-15", "15/01/2026"));

        // Act
        var exception = await Assert.ThrowsAsync<ReferenceDataValidationException>(
            async () => await importer.ImportAsync(document, TestContext.Current.CancellationToken));

        // Assert
        Assert.Contains("yyyy-MM-dd", exception.Message);
    }

    /// <summary>Verifies that duplicate and non-positive species identifiers are rejected.</summary>
    [Fact]
    public async Task Rejects_duplicate_or_non_positive_species_identifiers()
    {
        // Arrange
        var importer = new JsonReferenceDataImporter();
        using var document = CreateStream(CreateValidJson().Replace(
            "{ \"speciesId\": 2, \"name\": \"Example Two\" }",
            "{ \"speciesId\": 1, \"name\": \"Duplicate\" }"));

        // Act
        var exception = await Assert.ThrowsAsync<ReferenceDataValidationException>(
            async () => await importer.ImportAsync(document, TestContext.Current.CancellationToken));

        // Assert
        Assert.Contains("positive and unique", exception.Message);
    }

    private static MemoryStream CreateStream(string content) =>
        new(Encoding.UTF8.GetBytes(content));

    private static string CreateValidJson() => """
        {
          "schemaVersion": "1.0",
          "provenance": {
            "sourceUrl": "https://example.test/reference-data",
            "retrievedOn": "2026-01-15",
            "license": "CC BY 4.0",
            "transformation": "Normalized names and retained stable identifiers.",
            "requiredAtRuntime": true
          },
          "entries": [
            { "speciesId": 1, "name": "Example One" },
            { "speciesId": 2, "name": "Example Two" }
          ]
        }
        """;
}
