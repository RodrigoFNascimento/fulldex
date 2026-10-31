using FullDex.Application;

namespace FullDex.Infrastructure;

/// <summary>
/// Validates and maps provider-neutral external reference entries.
/// </summary>
public sealed class ExternalReferenceDataMapper : IExternalReferenceDataMapper
{
    /// <inheritdoc />
    public IReadOnlyList<ReferenceDataEntry> Map(IEnumerable<ExternalReferenceDataEntry> entries)
    {
        ArgumentNullException.ThrowIfNull(entries);

        var mappedEntries = new List<ReferenceDataEntry>();
        var sourceKeys = new HashSet<string>(StringComparer.Ordinal);
        var speciesIds = new HashSet<int>();

        foreach (var entry in entries)
        {
            if (entry is null)
            {
                throw new ReferenceDataValidationException("An external reference-data entry cannot be null.");
            }

            if (string.IsNullOrWhiteSpace(entry.SourceKey))
            {
                throw new ReferenceDataValidationException("Each external reference-data source key is required.");
            }

            if (!sourceKeys.Add(entry.SourceKey))
            {
                throw new ReferenceDataValidationException("Each external reference-data source key must be unique.");
            }

            if (entry.SpeciesId <= 0 || !speciesIds.Add(entry.SpeciesId))
            {
                throw new ReferenceDataValidationException("Each external reference-data speciesId must be positive and unique.");
            }

            if (string.IsNullOrWhiteSpace(entry.Name))
            {
                throw new ReferenceDataValidationException("Each external reference-data name is required.");
            }

            mappedEntries.Add(new ReferenceDataEntry(entry.SpeciesId, entry.Name));
        }

        if (mappedEntries.Count == 0)
        {
            throw new ReferenceDataValidationException("The external reference-data entries collection cannot be empty.");
        }

        return mappedEntries;
    }
}
