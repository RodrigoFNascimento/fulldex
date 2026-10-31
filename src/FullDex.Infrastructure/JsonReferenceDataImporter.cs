using FullDex.Application;
using System.Globalization;
using System.Text.Json;

namespace FullDex.Infrastructure;

/// <summary>
/// Imports and validates the versioned JSON reference-data schema.
/// </summary>
public sealed class JsonReferenceDataImporter : IReferenceDataImporter
{
    private const string SupportedSchemaVersion = "1.0";

    public async ValueTask<ReferenceDataSet> ImportAsync(
        Stream referenceData,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(referenceData);

        try
        {
            using var document = await JsonDocument.ParseAsync(referenceData, cancellationToken: cancellationToken);
            return ParseDocument(document.RootElement);
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (JsonException exception)
        {
            throw new ReferenceDataValidationException("The reference-data document is not valid JSON.", exception);
        }
        catch (InvalidOperationException exception)
        {
            throw new ReferenceDataValidationException("The reference-data document has an invalid JSON shape.", exception);
        }
    }

    private static ReferenceDataSet ParseDocument(JsonElement root)
    {
        if (root.ValueKind != JsonValueKind.Object)
        {
            throw Invalid("The reference-data document must be a JSON object.");
        }

        var schemaVersion = GetRequiredString(root, "schemaVersion");
        if (!string.Equals(schemaVersion, SupportedSchemaVersion, StringComparison.Ordinal))
        {
            throw Invalid($"The reference-data schema version '{schemaVersion}' is not supported.");
        }

        var provenance = ParseProvenance(GetRequiredObject(root, "provenance"));
        var entries = ParseEntries(GetRequiredArray(root, "entries"));
        return new ReferenceDataSet(schemaVersion, provenance, entries);
    }

    private static ReferenceDataProvenance ParseProvenance(JsonElement provenance)
    {
        var sourceUrl = GetRequiredString(provenance, "sourceUrl");
        if (!Uri.TryCreate(sourceUrl, UriKind.Absolute, out _))
        {
            throw Invalid("The provenance sourceUrl must be an absolute URL or publication address.");
        }

        var retrievedOnText = GetRequiredString(provenance, "retrievedOn");
        if (!DateOnly.TryParseExact(
                retrievedOnText,
                "yyyy-MM-dd",
                CultureInfo.InvariantCulture,
                DateTimeStyles.None,
                out var retrievedOn))
        {
            throw Invalid("The provenance retrievedOn must use the yyyy-MM-dd format.");
        }

        var license = GetRequiredString(provenance, "license");
        var transformation = GetRequiredString(provenance, "transformation");
        if (!provenance.TryGetProperty("requiredAtRuntime", out var requiredAtRuntime)
            || requiredAtRuntime.ValueKind is not JsonValueKind.True and not JsonValueKind.False)
        {
            throw Invalid("The provenance requiredAtRuntime field must be a Boolean.");
        }

        return new ReferenceDataProvenance(
            sourceUrl,
            retrievedOn,
            license,
            transformation,
            requiredAtRuntime.GetBoolean());
    }

    private static IReadOnlyList<ReferenceDataEntry> ParseEntries(JsonElement entriesElement)
    {
        if (entriesElement.GetArrayLength() == 0)
        {
            throw Invalid("The reference-data entries array cannot be empty.");
        }

        var entries = new List<ReferenceDataEntry>(entriesElement.GetArrayLength());
        var speciesIds = new HashSet<int>();
        foreach (var entryElement in entriesElement.EnumerateArray())
        {
            if (entryElement.ValueKind != JsonValueKind.Object)
            {
                throw Invalid("Each reference-data entry must be a JSON object.");
            }

            var speciesId = GetRequiredInt(entryElement, "speciesId");
            if (speciesId <= 0 || !speciesIds.Add(speciesId))
            {
                throw Invalid("Each reference-data speciesId must be positive and unique.");
            }

            var name = GetRequiredString(entryElement, "name");
            entries.Add(new ReferenceDataEntry(speciesId, name));
        }

        return entries;
    }

    private static JsonElement GetRequiredObject(JsonElement parent, string propertyName)
    {
        if (!parent.TryGetProperty(propertyName, out var property)
            || property.ValueKind != JsonValueKind.Object)
        {
            throw Invalid($"The '{propertyName}' object is required.");
        }

        return property;
    }

    private static JsonElement GetRequiredArray(JsonElement parent, string propertyName)
    {
        if (!parent.TryGetProperty(propertyName, out var property)
            || property.ValueKind != JsonValueKind.Array)
        {
            throw Invalid($"The '{propertyName}' array is required.");
        }

        return property;
    }

    private static string GetRequiredString(JsonElement parent, string propertyName)
    {
        if (!parent.TryGetProperty(propertyName, out var property)
            || property.ValueKind != JsonValueKind.String)
        {
            throw Invalid($"The '{propertyName}' string is required.");
        }

        var value = property.GetString();
        if (string.IsNullOrWhiteSpace(value))
        {
            throw Invalid($"The '{propertyName}' string cannot be empty.");
        }

        return value;
    }

    private static int GetRequiredInt(JsonElement parent, string propertyName)
    {
        if (!parent.TryGetProperty(propertyName, out var property)
            || property.ValueKind != JsonValueKind.Number
            || !property.TryGetInt32(out var value))
        {
            throw Invalid($"The '{propertyName}' integer is required.");
        }

        return value;
    }

    private static ReferenceDataValidationException Invalid(string message) =>
        new(message);
}
